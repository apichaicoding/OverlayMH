
using System;
using System.Collections.Generic;
using System.Linq;

namespace JoanHunter.Core
{
    public sealed class DpsCalculator
    {
        private readonly Queue<DamageData> _damageHistory = new();

        private readonly TimeSpan _window =
            TimeSpan.FromSeconds(5);

        public void AddDamage(DamageData damage)
        {
            _damageHistory.Enqueue(damage);
            RemoveExpiredDamage(DateTime.Now);
        }

        public double CalculateDps()
        {
            RemoveExpiredDamage(DateTime.Now);

            double totalDamage =
                _damageHistory.Sum(x => (double)x.Damage);

            return totalDamage / _window.TotalSeconds;
        }

        private void RemoveExpiredDamage(DateTime now)
        {
            DateTime cutoff = now - _window;

            while (_damageHistory.Count > 0 &&
                   _damageHistory.Peek().Timestamp < cutoff)
            {
                _damageHistory.Dequeue();
            }
        }
    }
}
