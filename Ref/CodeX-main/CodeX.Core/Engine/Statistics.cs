using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace CodeX.Core.Engine
{
    public static class Statistics
    {
        public static Dictionary<string, Statistic> AllStatistics = new Dictionary<string, Statistic>();

        static Statistics()
        {
            Commands.Register("Stats", "", GetAllStatistics);
        }

        public static Statistic Register(string name, StatisticType type)
        {
            var namel = name.ToLowerInvariant();

            var stat = new Statistic(name, type);

            //if (AllStatistics.ContainsKey(namel) == false)
            {
                AllStatistics[namel] = stat;
            }

            //Console.Write(name, stat.ToString());

            return stat;
        }

        public static bool ConsoleTryGet(CodeXCore core, string name)
        {
            if (AllStatistics.TryGetValue(name, out var stat))
            {
                var result = stat.ToString();
                if (!string.IsNullOrEmpty(result))
                {
                    Console.Write(core, stat.Name, result);
                }
                return true;
            }
            return false;
        }


        private static string GetAllStatistics()
        {
            var sb = new StringBuilder();
            foreach (var kvp in AllStatistics)
            {
                sb.AppendLine();
                sb.AppendFormat(" {0} : {1}", kvp.Value.Name, kvp.Value.ToString());
            }
            return sb.ToString();
        }

    }

    public enum StatisticType
    {
        Timer = 0,
        Memory = 1,
        Counter = 2,
    }
    public class Statistic
    {
        public string Name;
        public StatisticType Type;
        private Stopwatch Timer = new Stopwatch();
        public double Elapsed = 0;
        public long TotalBytes = 0;
        private int Counter = 0;
        public int CounterValue = 0;

        public Statistic(string name, StatisticType type)
        {
            Name = name;
            Type = type;
        }

        public void RestartTimer()
        {
            Elapsed = Timer.Elapsed.TotalSeconds;
            Timer.Restart();
        }
        public void StartTimer()
        {
            Timer.Restart();
        }
        public void StopTimer()
        {
            Timer.Stop();
            Elapsed = Timer.Elapsed.TotalSeconds;
        }

        public void AddBytes(long bytes)
        {
            TotalBytes += bytes;
        }
        public void SubBytes(long bytes)
        {
            TotalBytes -= bytes;
        }
        public void SetBytes(long bytes)
        {
            TotalBytes = bytes;
        }

        public void NewFrame()
        {
            CounterValue = Counter;
            Counter = 0;
        }
        public void IncrementCounter()
        {
            Counter++;
        }
        public void AddCounter(int n)
        {
            Counter += n;
        }
        public void SetCounter(int n)
        {
            CounterValue = n;
            Counter = 0;
        }

        public override string ToString()
        {
            switch (Type)
            {
                case StatisticType.Timer:
                    if (Elapsed < 0.0001) return (Elapsed * 1000000.0).ToString("F2") + " μs";
                    if (Elapsed < 0.1) return (Elapsed * 1000.0).ToString("F2") + " ms";
                    return Elapsed.ToString("F2") + " s";
                case StatisticType.Memory:
                    return TextUtil.GetBytesReadable(TotalBytes);
                case StatisticType.Counter:
                    return CounterValue.ToString();
            }
            return base.ToString();
        }
    }


}
