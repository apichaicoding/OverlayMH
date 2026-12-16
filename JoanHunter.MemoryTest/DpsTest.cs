
using System;
using JoanHunter.Core;

namespace JoanHunter.MemoryTest
{
    public static class DpsTest
    {
        public static void Run()
        {
            var calculator = new DpsCalculator();

            DateTime now = DateTime.Now;

            calculator.AddDamage(
                new DamageData("Player 1", 1000, now));

            calculator.AddDamage(
                new DamageData("Player 1", 1500, now));

            calculator.AddDamage(
                new DamageData("Player 1", 2500, now));

            double dps = calculator.CalculateDps();

            Console.WriteLine();
            Console.WriteLine("========== DPS TEST ==========");

            Console.WriteLine($"Total Damage: 5000");
            Console.WriteLine($"DPS: {dps:N0}");

            if (Math.Abs(dps - 1000) < 0.01)
            {
                Console.WriteLine("DPS TEST PASSED!");
            }
            else
            {
                Console.WriteLine("DPS TEST FAILED!");
            }
        }
    }
}