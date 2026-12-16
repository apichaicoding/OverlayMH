
$source = 'D:\Developer\HunterPie\HunterPie.UI\Resources\Icons.xaml'
$dest = 'JoanHunter.App\Assets\Weapons\WeaponIcons.xaml'

$names = @(
    'ICON_GREATSWORD',
    'ICON_SWORDANDSHIELD',
    'ICON_DUALBLADES',
    'ICON_LONGSWORD',
    'ICON_HAMMER',
    'ICON_HUNTINGHORN',
    'ICON_LANCE',
    'ICON_GUNLANCE',
    'ICON_SWITCHAXE',
    'ICON_CHARGEBLADE',
    'ICON_INSECTGLAIVE',
    'ICON_BOW',
    'ICON_HEAVYBOWGUN',
    'ICON_LIGHTBOWGUN'
)

[xml]$src = Get-Content -LiteralPath $source -Raw -Encoding UTF8

$ns = New-Object System.Xml.XmlNamespaceManager($src.NameTable)
$ns.AddNamespace('x', 'http://schemas.microsoft.com/winfx/2006/xaml')
$ns.AddNamespace('p', 'http://schemas.microsoft.com/winfx/2006/xaml/presentation')

$root = $src.CreateElement(
    'ResourceDictionary',
    'http://schemas.microsoft.com/winfx/2006/xaml/presentation'
)

$root.SetAttribute(
    'xmlns:x',
    'http://www.w3.org/2000/xmlns/',
    'http://schemas.microsoft.com/winfx/2006/xaml'
)

foreach ($name in $names) {
    $xpath = "//p:DrawingImage[@x:Key='$name']"
    $node = $src.SelectSingleNode($xpath, $ns)

    if ($null -eq $node) {
        throw "Missing icon: $name"
    }

    [void]$root.AppendChild($src.ImportNode($node, $true))
}

$out = New-Object System.Xml.XmlDocument
[void]$out.AppendChild($out.ImportNode($root, $true))

New-Item -ItemType Directory -Force (Split-Path $dest) | Out-Null

$out.Save((Join-Path (Get-Location) $dest))

Write-Host "Exported $($names.Count) weapon icons to $dest"
