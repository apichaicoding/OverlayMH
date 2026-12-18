using System.Linq;
using System.Windows.Media.Imaging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Controls;
using System.Threading.Tasks;

using JoanHunter.Core;
using JoanHunter.Game;
using JoanHunter.Memory;

namespace JoanHunter.App
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer _liveDataTimer = new();
        private readonly MhwGameSession _sessionManager = new();

        private ProcessMemoryReader? _memory;
        private MhwPartyDamageReader? _partyDamageReader;
        private MhwMonsterReader? _monsterReader;
        private MhwMonsterSizeReader? _sizeReader;
        private MhwQuestTimerReader? _questTimerReader;
        private MhwQuestDataReader? _questDataReader;

        private int _connectedProcessId;

        private readonly Dictionary<ulong, float> _lastMonsterHp = new();
        private readonly Dictionary<ulong, int> _monsterIds = new();
        private readonly Dictionary<ulong, MonsterDisplay> _displayByAddress = new();
        private readonly Dictionary<ulong, int> _iconIdByAddress = new();

        public ObservableCollection<MonsterDisplay> MonsterDisplays { get; }
            = new();

        private float _totalDamage;

        // Quest performance tracking
        private bool _questTrackingActive;
        private bool _questSummaryFrozen;
        private int _currentQuestState;
        private double _currentQuestElapsedSeconds;

        private readonly Dictionary<int, HunterGraphSeries> _hunterGraphData = new();

        public ObservableCollection<HunterGraphLegendItem> HunterGraphLegend { get; }
            = new();

        public ObservableCollection<HunterDisplay> HunterDisplays { get; }
            = new();

        private static readonly SolidColorBrush[] HunterGraphBrushes =
        {
            new(Color.FromRgb(56, 189, 248)),  // Hunter 1 - Blue
            new(Color.FromRgb(74, 222, 128)),  // Hunter 2 - Green
            new(Color.FromRgb(251, 191, 36)),  // Hunter 3 - Yellow
            new(Color.FromRgb(248, 113, 113))  // Hunter 4 - Red
        };

        private static readonly SolidColorBrush GreenBrush =
            new(Color.FromRgb(74, 222, 128));

        private static readonly SolidColorBrush YellowBrush =
            new(Color.FromRgb(251, 191, 36));

        private static readonly SolidColorBrush RedBrush =
            new(Color.FromRgb(248, 113, 113));

        private static readonly SolidColorBrush GrayBrush =
            new(Color.FromRgb(156, 163, 175));

        private static readonly SolidColorBrush GoldCrownBrush =
            new(Color.FromRgb(255, 196, 0));

        private static readonly SolidColorBrush SilverCrownBrush =
            new(Color.FromRgb(210, 220, 230));

        private static readonly SolidColorBrush MiniCrownBrush =
            new(Color.FromRgb(100, 220, 255));

        public MainWindow()
        {
            InitializeComponent();

            DataContext = this;

            HunterDpsGraphCanvas.SizeChanged +=
                (_, _) => RenderHunterDpsGraph();

            ResetOverlay();

            _liveDataTimer.Interval =
                TimeSpan.FromMilliseconds(500);

            _liveDataTimer.Tick += LiveDataTimer_Tick;
            _liveDataTimer.Start();

            UpdateLiveData();
        }

        private void LiveDataTimer_Tick(
            object? sender,
            EventArgs e)
        {
            UpdateLiveData();
        }

        private void UpdateLiveData()
        {
            try
            {
                if (!_sessionManager.TryConnect(
                    out MhwGameSessionInfo? session,
                    out string error) || session == null)
                {
                    ReleaseConnection();
                    ResetDamageTracking();

                    SetGameStatus(
                        "GAME: NOT DETECTED",
                        YellowBrush);

                    return;
                }

                if (_memory == null ||
                    _connectedProcessId != session.ProcessId)
                {
                    ReleaseConnection();
                    ResetDamageTracking();

                    if (!ProcessMemoryReader.TryAttach(
                        session.ProcessId,
                        out ProcessMemoryReader? memory,
                        out error) || memory == null)
                    {
                        SetGameStatus(
                            "MEMORY: ATTACH FAILED",
                            RedBrush);

                        return;
                    }

                    _memory = memory;
                    _connectedProcessId = session.ProcessId;

                    _monsterReader = new MhwMonsterReader(
                        _memory,
                        session);

                    _sizeReader = new MhwMonsterSizeReader(
                        _memory);

                    _questTimerReader = new MhwQuestTimerReader(
                        _memory,
                        session);

                    _questDataReader = new MhwQuestDataReader(
                        _memory,
                        session);

                    _partyDamageReader = new MhwPartyDamageReader(
                        _memory,
                        session);
                }

                // Update quest timer and faint counter.
                LogQuestState();
                UpdateQuestTimer();
                UpdateCenterVersionVisibility();

                // Keep the final quest summary on screen.
                // Do not read or overwrite the final Monster / Hunter / Graph data.
                if (_questSummaryFrozen)
                {
                    SetGameStatus(
                        $"LIVE DATA | {GetQuestStateName(_currentQuestState)}",
                        GreenBrush);

                    return;
                }

                UpdatePartyDamageMetrics();

                if (_monsterReader == null ||
                    !_monsterReader.TryReadMonsters(
                        out IReadOnlyList<MhwMonsterInfo> monsters,
                        out error))
                {
                    MonsterDisplays.Clear();
                    _displayByAddress.Clear();

                    UpdatePerformanceMetrics();

                    SetGameStatus(
                        "GAME: WAITING FOR MONSTERS",
                        YellowBrush);

                    return;
                }

                var seenAddresses = new HashSet<ulong>();

                foreach (MhwMonsterInfo monster in monsters)
                {
                    ulong address = monster.Address;

                    seenAddresses.Add(address);

                    float currentHp = monster.Data.CurrentHp;
                    float maxHp = monster.Data.MaxHp;

                    if (_monsterIds.TryGetValue(
                        address,
                        out int previousId) &&
                        previousId != monster.MonsterId)
                    {
                        _lastMonsterHp.Remove(address);
                    }

                    _monsterIds[address] = monster.MonsterId;

                    if (_lastMonsterHp.TryGetValue(
                        address,
                        out float oldHp))
                    {
                        float damage = oldHp - currentHp;

                        if (damage > 0)
                        {
                            _totalDamage += damage;
                        }
                    }

                    _lastMonsterHp[address] = currentHp;

                    if (!_displayByAddress.TryGetValue(
                        address,
                        out MonsterDisplay? display))
                    {
                        // Display at most 3 monsters.
                        // Continue tracking HP for other monsters.
                        if (MonsterDisplays.Count >= 3)
                            continue;

                        display = new MonsterDisplay(address);

                        _displayByAddress[address] = display;
                        MonsterDisplays.Add(display);
                    }

                    display.MonsterName =
                        MonsterLocalization.GetName(
                            monster.MonsterId,
                            monster.Data.MonsterName
                        );

                    int monsterId = monster.MonsterId;

                    if (!_iconIdByAddress.TryGetValue(
                        address,
                        out int previousIconId) ||
                        previousIconId != monsterId ||
                        string.IsNullOrEmpty(display.ImagePath))
                    {
                        _iconIdByAddress[address] = monsterId;

                        display.ImagePath = string.Empty;

                        LoadMonsterIcon(address, monsterId);
                    }

                    display.MonsterIdText =
                        $"MONSTER ID: {monster.MonsterId}";

                    display.HpText =
                        $"{currentHp:N0} / {maxHp:N0}";

                    display.HpPercentage =
                        Math.Clamp(
                            monster.Data.HpPercentage,
                            0,
                            100);

                    UpdateCrown(
                        display,
                        monster.MonsterId,
                        address);
                }

                for (int i = MonsterDisplays.Count - 1; i >= 0; i--)
                {
                    MonsterDisplay display = MonsterDisplays[i];

                    if (!seenAddresses.Contains(display.Address))
                    {
                        MonsterDisplays.RemoveAt(i);
                        _displayByAddress.Remove(display.Address);
                    }
                }

                // Lowest HP% first.
                var sorted = MonsterDisplays
                    .OrderBy(m => m.HpPercentage)
                    .ToList();

                for (int target = 0; target < sorted.Count; target++)
                {
                    int current = MonsterDisplays.IndexOf(sorted[target]);

                    if (current != target)
                        MonsterDisplays.Move(current, target);
                }

                UpdatePerformanceMetrics();

                SetGameStatus(
                    $"LIVE DATA | MONSTERS: {monsters.Count}",
                    GreenBrush);
            }
            catch (Exception)
            {
                ResetDamageTracking();

                SetGameStatus(
                    "MEMORY: READ ERROR",
                    RedBrush);

                ReleaseConnection();
            }
        }

        private void UpdateQuestTimer()
        {
            if (_questTimerReader == null)
                return;

            if (!_questTimerReader.TryReadQuestData(
                out int questState,
                out double elapsedSeconds,
                out string error))
            {
                QuestStateText.Text = "TIMER UNAVAILABLE";
                QuestStateText.Foreground = RedBrush;
                return;
            }

            // InQuest = 2
            if (questState == 2)
            {
                if (!_questTrackingActive)
                    StartNewQuestTracking();

                _questTrackingActive = true;
                _questSummaryFrozen = false;

                _currentQuestState = questState;
                _currentQuestElapsedSeconds = Math.Max(0, elapsedSeconds);

                UpdateFaintCounter(questState);

                QuestStateText.Text = "IN QUEST";
                QuestStateText.Foreground = GreenBrush;

                UpdateQuestTimerDisplay(elapsedSeconds);
                return;
            }

            _currentQuestState = questState;

            // Quest ended: preserve the final summary.
            // States 3-7 are terminal quest states.
            if (questState >= 3 && questState <= 7)
            {
                if (_questTrackingActive)
                {
                    _questSummaryFrozen = true;
                    _questTrackingActive = true;
                }

                QuestStateText.Text = GetQuestStateName(questState);
                QuestStateText.Foreground = YellowBrush;

                return;
            }

            // Lobby / not in quest:
            // Clear the previous summary and show the version screen.
            _questTrackingActive = false;
            _questSummaryFrozen = false;

            StartNewQuestTracking();

            ResetFaintCounter();
            ResetQuestTimer();

            if (GraphEndTimeText != null)
                GraphEndTimeText.Text = "00:00";
        }

        private void StartNewQuestTracking()
        {
            _questSummaryFrozen = false;
            
            _totalDamage = 0;

            // Avoid counting HP differences from before the new quest.
            _lastMonsterHp.Clear();
            _monsterIds.Clear();

            _hunterGraphData.Clear();
            HunterGraphLegend.Clear();
            HunterDisplays.Clear();

            _currentQuestElapsedSeconds = 0;

            RenderHunterDpsGraph();
        }

        private void UpdatePerformanceMetrics()
        {
            RenderHunterDpsGraph();
        }


        private const int HunterDpsPlotSamplingSeconds = 10;

        private void UpdatePartyDamageMetrics()
        {
            if (!_questTrackingActive || _questSummaryFrozen)
                return;

            if (_partyDamageReader == null ||
                !_partyDamageReader.TryReadPartyMembers(
                    out IReadOnlyList<MhwPartyMemberDamage> members,
                    out string error))
            {
                // Keep updating the graph with the latest known damage.
                var cachedHunters = _hunterGraphData
                    .Select(pair => (
                        Slot: pair.Key,
                        Address: pair.Value.MemberAddress,
                        Name: pair.Value.Name,
                        TotalDamage: pair.Value.LastTotalDamage))
                    .ToList();

                UpdateHunterDpsGraph(cachedHunters);
                return;
            }

            // The party list can be empty once the hunt is over: keep the last values.
            if (members.Count == 0)
                return;

            long teamDamage = members
                .Where(m => m.Slot >= 0 && m.Slot < 4)
                .Sum(m => (long)Math.Max(0, m.TotalDamage));

            var hunters =
                new List<(int Slot, ulong Address, string Name, int TotalDamage)>();

            var updatedSlots = new HashSet<int>();

            foreach (MhwPartyMemberDamage member in members)
            {
                if (member.Slot < 0 || member.Slot >= 4)
                    continue;

                int slot = member.Slot;
                int totalDamage = Math.Max(0, member.TotalDamage);

                updatedSlots.Add(slot);

                HunterDisplay? display = HunterDisplays
                    .FirstOrDefault(item => item.Slot == slot);

                if (display == null)
                {
                    display = new HunterDisplay(
                        slot,
                        HunterGraphBrushes[slot]);

                    HunterDisplays.Add(display);
                }

                display.Name = member.Name;
                display.Weapon = member.Weapon;
                display.HunterRank = member.HunterRank;
                display.MasterRank = member.MasterRank;
                display.TotalDamage = totalDamage;

                display.DamageShare = teamDamage > 0
                    ? totalDamage * 100.0 / teamDamage
                    : 0;

                hunters.Add((
                    slot,
                    member.Address,
                    member.Name,
                    totalDamage
                ));
            }

            // Remove members no longer present.
            for (int i = HunterDisplays.Count - 1; i >= 0; i--)
            {
                if (!updatedSlots.Contains(HunterDisplays[i].Slot))
                    HunterDisplays.RemoveAt(i);
            }

            for (int i = 0; i < _hunterGraphData.Count;)
            {
                int slot = _hunterGraphData.Keys.ElementAt(i);

                if (!updatedSlots.Contains(slot))
                    _hunterGraphData.Remove(slot);
                else
                    i++;
            }

            // Sort by damage while preserving each Hunter's slot color.
            var orderedHunters = HunterDisplays
                .OrderByDescending(h => h.TotalDamage)
                .ThenBy(h => h.Slot)
                .ToList();

            for (int target = 0; target < orderedHunters.Count; target++)
            {
                int current = HunterDisplays.IndexOf(orderedHunters[target]);

                if (current != target)
                    HunterDisplays.Move(current, target);
            }

            UpdateHunterDpsGraph(hunters);
        }

        private void UpdateHunterDpsGraph(
            IReadOnlyList<(int Slot, ulong Address, string Name, int TotalDamage)> hunters)
        {
            if (!_questTrackingActive || _questSummaryFrozen)
                return;

            double elapsedSeconds =
                Math.Max(0, _currentQuestElapsedSeconds);

            HunterGraphLegend.Clear();

            foreach (var hunter in hunters)
            {
                if (hunter.Slot < 0 || hunter.Slot >= 4)
                    continue;

                int slot = hunter.Slot;
                int totalDamage = Math.Max(0, hunter.TotalDamage);

                if (!_hunterGraphData.TryGetValue(
                    slot,
                    out HunterGraphSeries? series) ||
                    series.MemberAddress != hunter.Address)
                {
                    series = new HunterGraphSeries(
                        hunter.Name,
                        HunterGraphBrushes[slot])
                    {
                        MemberAddress = hunter.Address,
                        JoinedAt = elapsedSeconds
                    };

                    _hunterGraphData[slot] = series;
                }

                series.Name = hunter.Name;

                // HunterPie ignores a zero reading and keeps the last damage.
                if (totalDamage == 0)
                    totalDamage = series.LastTotalDamage;

                // Joined late: existing damage was dealt over the whole quest.
                if (series.LastTotalDamage == 0 &&
                    totalDamage > 0 &&
                    series.JoinedAt > 30 &&
                    elapsedSeconds - series.JoinedAt <= 10)
                {
                    series.JoinedAt = 0;
                    series.Data.Clear();
                }

                // HunterPie default: RelativeToJoin.
                double timeSinceJoin = Math.Max(
                    1,
                    elapsedSeconds - Math.Min(elapsedSeconds, series.JoinedAt));

                double dps = totalDamage / timeSinceJoin;

                series.CurrentDps = dps;
                series.LastTotalDamage = totalDamage;

                HunterDisplay? display = HunterDisplays
                    .FirstOrDefault(item => item.Slot == slot);

                if (display != null)
                {
                    display.TotalDamage = totalDamage;
                    display.AverageDps = dps;
                }

                // HunterPie default: the graph plots the same DPS as the card.
                series.Data.Add((elapsedSeconds, dps));

                HunterGraphLegend.Add(
                    new HunterGraphLegendItem(
                        hunter.Name,
                        series.Color));
            }

            RenderHunterDpsGraph();
        }

        private void RenderHunterDpsGraph()
        {
            if (HunterDpsGraphCanvas == null)
                return;

            Canvas canvas = HunterDpsGraphCanvas;

            double width = canvas.ActualWidth;
            double height = canvas.ActualHeight;

            if (width <= 8 || height <= 12)
                return;

            canvas.Children.Clear();

            var samples = _hunterGraphData.Values
                .SelectMany(s => s.Data)
                .ToList();

            if (samples.Count == 0)
                return;

            // X axis starts at the first sample, not at 00:00.
            double minTime = samples.Min(s => s.Time);
            double timeSpan = Math.Max(
                1,
                _currentQuestElapsedSeconds - minTime);

            // HunterPie: minimum peak of 5, plus 15% headroom.
            double axisMax = Math.Max(5, samples.Max(s => s.Value)) * 1.15;

            double graphLeft = 4;
            double graphBottom = height - 6;
            double graphHeight = height - 12;
            double graphWidth = width - 8;

            // Dashed grid lines with DPS labels.
            for (int step = 1; step <= 2; step++)
            {
                double value = axisMax * step / 3;
                double y = graphBottom - (value / axisMax) * graphHeight;

                canvas.Children.Add(new Line
                {
                    X1 = graphLeft,
                    X2 = width - 4,
                    Y1 = y,
                    Y2 = y,
                    Stroke = GrayBrush,
                    StrokeThickness = 0.5,
                    StrokeDashArray = new DoubleCollection { 4, 4 },
                    Opacity = 0.5
                });

                var label = new TextBlock
                {
                    Text = $"{value:0.00}/s",
                    Foreground = GrayBrush,
                    FontSize = 8
                };

                Canvas.SetLeft(label, graphLeft);
                Canvas.SetTop(label, y - 11);
                canvas.Children.Add(label);
            }

            foreach (HunterGraphSeries series in _hunterGraphData.Values)
            {
                if (series.Data.Count < 2)
                    continue;

                var points = series.Data
                    .Select(sample => new Point(
                        Math.Clamp(
                            graphLeft + (sample.Time - minTime) / timeSpan * graphWidth,
                            graphLeft,
                            width - 4),
                        Math.Clamp(
                            graphBottom - sample.Value / axisMax * graphHeight,
                            0,
                            graphBottom)))
                    .ToList();

                // Straight lines (LineSmoothness = 0).
                var lineFigure = new PathFigure
                {
                    StartPoint = points[0],
                    IsClosed = false,
                    IsFilled = false
                };

                lineFigure.Segments.Add(
                    new PolyLineSegment(points.Skip(1), true));

                var areaFigure = new PathFigure
                {
                    StartPoint = new Point(points[0].X, graphBottom),
                    IsClosed = true,
                    IsFilled = true
                };

                areaFigure.Segments.Add(
                    new PolyLineSegment(points, false));

                areaFigure.Segments.Add(
                    new LineSegment(
                        new Point(points[^1].X, graphBottom),
                        false));

                Color color = ((SolidColorBrush)series.Color).Color;

                // Area fades out toward the bottom.
                canvas.Children.Add(new System.Windows.Shapes.Path
                {
                    Data = new PathGeometry(new[] { areaFigure }),
                    Fill = new LinearGradientBrush(
                        Color.FromArgb(90, color.R, color.G, color.B),
                        Color.FromArgb(0, color.R, color.G, color.B),
                        90)
                });

                canvas.Children.Add(new System.Windows.Shapes.Path
                {
                    Data = new PathGeometry(new[] { lineFigure }),
                    Stroke = series.Color,
                    StrokeThickness = 1
                });
            }
        }

        private static PathGeometry CreateSmoothGraphGeometry(
            IReadOnlyList<Point> points,
            double graphBottom,
            bool closeArea)
        {
            var figure = new PathFigure
            {
                StartPoint = points[0],
                IsClosed = closeArea,
                IsFilled = closeArea
            };

            for (int i = 0; i < points.Count - 1; i++)
            {
                Point p0 = i > 0
                    ? points[i - 1]
                    : points[i];

                Point p1 = points[i];
                Point p2 = points[i + 1];

                Point p3 = i + 2 < points.Count
                    ? points[i + 2]
                    : points[i + 1];

                Point control1 = new(
                    p1.X + (p2.X - p0.X) / 6.0,
                    p1.Y + (p2.Y - p0.Y) / 6.0);

                Point control2 = new(
                    p2.X - (p3.X - p1.X) / 6.0,
                    p2.Y - (p3.Y - p1.Y) / 6.0);

                figure.Segments.Add(
                    new BezierSegment(
                        control1,
                        control2,
                        p2,
                        true));
            }

            if (closeArea)
            {
                figure.Segments.Add(
                    new LineSegment(
                        new Point(points[^1].X, graphBottom),
                        true));

                figure.Segments.Add(
                    new LineSegment(
                        new Point(points[0].X, graphBottom),
                        true));
            }

            var geometry = new PathGeometry();
            geometry.Figures.Add(figure);

            return geometry;
        }

        public sealed class HunterGraphSeries
        {
            public string Name { get; set; }

            public Brush Color { get; }

            public ulong MemberAddress { get; set; }

            public double JoinedAt { get; set; }

            public double CurrentDps { get; set; }

            public int LastTotalDamage { get; set; }

            // Graph samples: (time, DPS)
            public List<(double Time, double Value)> Data { get; }
                = new();

            // HunterPie-style cumulative damage samples.
            public List<int> DamageHistory { get; }
                = new();

            public HunterGraphSeries(string name, Brush color)
            {
                Name = name;
                Color = color;
            }
        }

        public sealed class HunterGraphLegendItem
        {
            public string Name { get; }

            public Brush Color { get; }

            public HunterGraphLegendItem(
                string name,
                Brush color)
            {
                Name = name;
                Color = color;
            }
        }

        private void UpdateFaintCounter(int questState)
        {
            if (FaintText == null)
                return;

            // Show the counter during a quest or just after completion.
            if (questState < 2 || questState > 7)
            {
                ResetFaintCounter();
                return;
            }

            if (_questDataReader == null)
            {
                FaintText.Text = "-- / --";
                FaintText.Foreground = RedBrush;
                return;
            }

            if (!_questDataReader.TryReadDeaths(
                out int deaths,
                out int maxDeaths,
                out string error))
            {
                FaintText.Text = "UNAVAILABLE";
                FaintText.Foreground = RedBrush;
                return;
            }

            FaintText.Text = $"{deaths} / {maxDeaths}";

            FaintText.Foreground =
                deaths >= maxDeaths
                    ? RedBrush
                    : deaths > 0
                        ? YellowBrush
                        : GreenBrush;
        }

        private void ResetFaintCounter()
        {
            if (FaintText == null)
                return;

            FaintText.Text = "-- / --";
            FaintText.Foreground = GrayBrush;
        }

        private string GetQuestStateName(int state)
        {
            return state switch
            {
                3 => "SUCCESS",
                4 => "COMPLETED",
                5 => "FAILED",
                6 => "ABANDONED",
                7 => "QUIT",
                _ => "WAITING"
            };
        }

        private void UpdateQuestTimerDisplay(double elapsedSeconds)
        {
            TimeSpan elapsed = TimeSpan.FromSeconds(
                Math.Max(0, elapsedSeconds));

            if (elapsed.TotalHours >= 1)
            {
                QuestTimerText.Text =
                    elapsed.ToString(@"hh\:mm\:ss");
            }
            else
            {
                QuestTimerText.Text =
                    elapsed.ToString(@"mm\:ss");
            }

            if (GraphEndTimeText != null)
            {
                GraphEndTimeText.Text =
                    elapsed.ToString(@"hh\:mm\:ss");
            }
        }

        private void ResetQuestTimer()
        {
            if (QuestTimerText != null)
                QuestTimerText.Text = "00:00";

            if (QuestStateText != null)
            {
                QuestStateText.Text = "WAITING";
                QuestStateText.Foreground = YellowBrush;
            }
        }

        private void LoadMonsterIcon(
            ulong address,
            int monsterId)
        {
            string? imagePath =
                MonsterIconService.GetIconPath(monsterId);

            System.Diagnostics.Debug.WriteLine(
                $"[MONSTER ICON] ID={monsterId}, Path={imagePath ?? "NULL"}");

            if (string.IsNullOrWhiteSpace(imagePath))
                return;

            if (!_displayByAddress.TryGetValue(
                address,
                out MonsterDisplay? display))
                return;

            display.ImagePath = imagePath;
        }

        private void UpdateCrown(
            MonsterDisplay display,
            int monsterId,
            ulong monsterAddress)
        {
            if (_sizeReader == null ||
                !_sizeReader.TryRead(
                    monsterAddress,
                    out MhwMonsterSizeData? sizeData) ||
                sizeData == null)
            {
                display.CrownText = string.Empty;
                display.CrownColor = Brushes.Transparent;
                return;
            }

            if (!MonsterCrownCalculator.TryCalculate(
                monsterId,
                sizeData.NormalizedSize,
                out MonsterCrown crown))
            {
                display.CrownText = string.Empty;
                display.CrownColor = Brushes.Transparent;
                return;
            }

            switch (crown)
            {
                case MonsterCrown.Gold:
                    display.CrownText = "♛";
                    display.CrownColor = GoldCrownBrush;
                    break;

                case MonsterCrown.Silver:
                    display.CrownText = "♛";
                    display.CrownColor = SilverCrownBrush;
                    break;

                case MonsterCrown.Mini:
                    display.CrownText = "♜";
                    display.CrownColor = MiniCrownBrush;
                    break;

                default:
                    display.CrownText = string.Empty;
                    display.CrownColor = Brushes.Transparent;
                    break;
            }
        }

        private void ResetDamageTracking()
        {
            _questSummaryFrozen = false;

            _lastMonsterHp.Clear();
            _monsterIds.Clear();

            _displayByAddress.Clear();
            MonsterDisplays.Clear();

            _totalDamage = 0;

            _questTrackingActive = false;
            _currentQuestState = 0;
            _currentQuestElapsedSeconds = 0;

            _hunterGraphData.Clear();
            HunterGraphLegend.Clear();
            HunterDisplays.Clear();

            RenderHunterDpsGraph();
            UpdateCenterVersionVisibility();
        }

        private void ResetOverlay()
        {
            ResetDamageTracking();
            ResetQuestTimer();
            ResetFaintCounter();

            SetGameStatus(
                "GAME: SEARCHING...",
                GrayBrush);
        }

        private void SetGameStatus(
            string message,
            SolidColorBrush color)
        {
            GameStatusText.Text = message;
            GameStatusText.Foreground = color;
        }

        private void ReleaseConnection()
        {
            _monsterReader = null;
            _sizeReader = null;
            _questTimerReader = null;
            _questDataReader = null;
            _partyDamageReader = null;

            ResetFaintCounter();

            _memory?.Dispose();
            _memory = null;

            _connectedProcessId = 0;

            ResetQuestTimer();
        }

        private void Header_MouseLeftButtonDown(
            object sender,
            MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void CopyHunterCards_Click(
            object sender,
            RoutedEventArgs e)
        {
            try
            {
                HunterCardsBorder.UpdateLayout();

                double width = HunterCardsBorder.ActualWidth;
                double height = HunterCardsBorder.ActualHeight;

                if (width <= 0 || height <= 0)
                    return;

                DpiScale dpi = VisualTreeHelper.GetDpi(
                    HunterCardsBorder);

                int pixelWidth = (int)Math.Ceiling(
                    width * dpi.DpiScaleX);

                int pixelHeight = (int)Math.Ceiling(
                    height * dpi.DpiScaleY);

                var bitmap = new RenderTargetBitmap(
                    pixelWidth,
                    pixelHeight,
                    dpi.PixelsPerInchX,
                    dpi.PixelsPerInchY,
                    PixelFormats.Pbgra32);

                var visual = new DrawingVisual();

                using (DrawingContext dc = visual.RenderOpen())
                {
                    dc.DrawRectangle(
                        new SolidColorBrush(Color.FromRgb(34, 52, 70)),
                        null,
                        new Rect(0, 0, width, height));

                    dc.DrawRectangle(
                        new VisualBrush(HunterCardsBorder),
                        null,
                        new Rect(0, 0, width, height));
                }

                bitmap.Render(visual);
                bitmap.Freeze();

                // Copy image only. No dialogs.
                Clipboard.SetImage(bitmap);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[COPY HUNTER CARDS] {ex.Message}");
            }
        }

        private void Close_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            _liveDataTimer.Stop();

            ReleaseConnection();

            base.OnClosed(e);
        }

        private void MoveWindow_MouseLeftButtonDown(
            object sender,
            MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void UpdateCenterVersionVisibility()
        {
            if (OverlayContentArea == null ||
                LiveDataPanel == null ||
                VersionOverlay == null ||
                VersionText == null)
            {
                return;
            }

            bool hasVisibleSection =
                ShowMonsterCheck.IsChecked == true ||
                ShowHunterCheck.IsChecked == true ||
                ShowGraphCheck.IsChecked == true;

            bool showVersion =
                !_questTrackingActive || !hasVisibleSection;

            LiveDataPanel.Visibility = showVersion
                ? Visibility.Collapsed
                : Visibility.Visible;

            VersionOverlay.Visibility = showVersion
                ? Visibility.Visible
                : Visibility.Collapsed;

            OverlayContentArea.Height = showVersion
                ? 140
                : double.NaN;

            string version =
                System.Reflection.Assembly
                    .GetExecutingAssembly()
                    .GetCustomAttributes(
                        typeof(System.Reflection.AssemblyInformationalVersionAttribute),
                        false)
                    .Cast<System.Reflection.AssemblyInformationalVersionAttribute>()
                    .FirstOrDefault()
                    ?.InformationalVersion ?? "1.0.1";

            VersionText.Text = $"JoanHunter v{version}";
        }
    }

    public sealed class HunterDisplay : INotifyPropertyChanged
    {
        public int Slot { get; }

        public Brush Color { get; }

        private string _name = string.Empty;
        private string _weapon = "Unknown";
        private short _hunterRank;
        private short _masterRank;
        private int _totalDamage;
        private double _averageDps;
        private double _damageShare;

        public string Name
        {
            get => _name;
            set => SetField(ref _name, value);
        }

        public string Weapon
        {
            get => _weapon;
            set => SetField(ref _weapon, value);
        }

        public short HunterRank
        {
            get => _hunterRank;
            set => SetField(ref _hunterRank, value);
        }

        public short MasterRank
        {
            get => _masterRank;
            set => SetField(ref _masterRank, value);
        }

        public int TotalDamage
        {
            get => _totalDamage;
            set => SetField(ref _totalDamage, value);
        }

        public double AverageDps
        {
            get => _averageDps;
            set => SetField(ref _averageDps, value);
        }

        public double DamageShare
        {
            get => _damageShare;
            set => SetField(ref _damageShare, value);
        }

        public string DamageShareText => $"{DamageShare:0.0}%";

        public string DamageText => TotalDamage.ToString("N0");

        public string DpsText => AverageDps.ToString("N1");

        public string RankText =>
            $"HR {HunterRank} / MR {MasterRank}";

        public HunterDisplay(int slot, Brush color)
        {
            Slot = slot;
            Color = color;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void SetField<T>(
            ref T field,
            T value,
            [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return;

            field = value;

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));

            if (propertyName == nameof(TotalDamage))
            {
                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(DamageText)));
            }

            if (propertyName == nameof(AverageDps))
            {
                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(DpsText)));
            }

            if (propertyName == nameof(DamageShare))
            {
                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(DamageShareText)));
            }

            if (propertyName == nameof(Weapon))
            {
                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(WeaponIcon)));
            }

            if (propertyName == nameof(HunterRank) ||
                propertyName == nameof(MasterRank))
            {
                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(RankText)));
            }
        }

        public ImageSource? WeaponIcon
        {
            get
            {
                string key = Weapon switch
                {
                    "Great Sword" => "ICON_GREATSWORD",
                    "Sword & Shield" => "ICON_SWORDANDSHIELD",
                    "Dual Blades" => "ICON_DUALBLADES",
                    "Long Sword" => "ICON_LONGSWORD",
                    "Hammer" => "ICON_HAMMER",
                    "Hunting Horn" => "ICON_HUNTINGHORN",
                    "Lance" => "ICON_LANCE",
                    "Gunlance" => "ICON_GUNLANCE",
                    "Switch Axe" => "ICON_SWITCHAXE",
                    "Charge Blade" => "ICON_CHARGEBLADE",
                    "Insect Glaive" => "ICON_INSECTGLAIVE",
                    "Bow" => "ICON_BOW",
                    "Heavy Bowgun" => "ICON_HEAVYBOWGUN",
                    "Light Bowgun" => "ICON_LIGHTBOWGUN",
                    _ => string.Empty
                };

                return string.IsNullOrEmpty(key)
                    ? null
                    : Application.Current?.MainWindow?.TryFindResource(key) as ImageSource;
            }
        }
    }

    public sealed class MonsterDisplay : INotifyPropertyChanged
    {
        public ulong Address { get; }

        private string _monsterName = string.Empty;
        private string _monsterIdText = string.Empty;
        private string _hpText = "-- / --";
        private double _hpPercentage;

        private string _imagePath = string.Empty;
        private string _crownText = string.Empty;
        private Brush _crownColor = Brushes.Transparent;

        public string HpPercentageText =>
            $"{HpPercentage:0}%";

        public string MonsterName
        {
            get => _monsterName;
            set => SetField(ref _monsterName, value);
        }

        public string MonsterIdText
        {
            get => _monsterIdText;
            set => SetField(ref _monsterIdText, value);
        }

        public string HpText
        {
            get => _hpText;
            set => SetField(ref _hpText, value);
        }

        public double HpPercentage
        {
            get => _hpPercentage;
            set
            {
                SetField(ref _hpPercentage, value);

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(
                        nameof(HpPercentageText)));
            }
        }

        public string ImagePath
        {
            get => _imagePath;
            set => SetField(ref _imagePath, value);
        }

        public string CrownText
        {
            get => _crownText;
            set => SetField(ref _crownText, value);
        }

        public Brush CrownColor
        {
            get => _crownColor;
            set => SetField(ref _crownColor, value);
        }

        public MonsterDisplay(ulong address)
        {
            Address = address;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void SetField<T>(
            ref T field,
            T value,
            [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return;

            field = value;

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(propertyName));
        }
    }

}
