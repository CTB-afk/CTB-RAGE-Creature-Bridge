using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Utilities
{
    public static class PerfTest
    {
        //just a place for random performance testing/experimentation

        public static void KeyPerfTest()
        {
            var rn = new Random(42);
            var nk = 100; //number of keys to use
            var kminl = 5; //key min length
            var kmaxl = 23; //key max length
            var nl = 1000000; //number of lookups to perform
            var iterations = 10; //number of test iterations
            var cleardicts = true; //whether or not to clear the dicts out between iterations
            var dw = new Dictionary<object, string>(nk);//warmup dict
            var d0 = new Dictionary<object, string>(nk);
            var d1 = new Dictionary<string, string>(nk);
            var d2 = new Dictionary<uint, string>(nk);
            var d3 = new Dictionary<JenkHash, string>(nk);
            var k0 = new object[nk];
            var k1 = new string[nk];
            var k2 = new uint[nk];
            var k3 = new JenkHash[nk];
            var chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz `1234567890-=~!@#$%^&*()_+[]\\{}|;':,./<>?";
            var l1 = new int[nl];
            var inssb = new StringBuilder();
            var getsb = new StringBuilder();

            var sw = new System.Diagnostics.Stopwatch();
            sw.Start();

            for (int n = 0; n < iterations; n++)
            {
                if (cleardicts)
                {
                    dw.Clear();
                    d0.Clear();
                    d1.Clear();
                    d2.Clear();
                    d3.Clear();
                }

                var sb = new StringBuilder();
                for (int i = 0; i < nk; i++)
                {
                    sb.Clear();
                    var rlen = rn.Next(kminl, kmaxl);
                    for (int j = 0; j < rlen; j++)
                    {
                        sb.Append(chars[rn.Next(chars.Length)]);
                    }
                    var str = sb.ToString();
                    k0[i] = new object();
                    k1[i] = str;
                    k2[i] = JenkHash.GenHash(str);
                    k3[i] = JenkHash.GenHash(str);
                }
                for (int i = 0; i < nl; i++)
                {
                    l1[i] = rn.Next(nk);
                }
                for (int i = 0; i < nk; i++) //warmup round
                {
                    var o = k0[i];
                    var s = k1[i];
                    dw[o] = s;
                }

                sw.Restart();//insertion test - object
                for (int i = 0; i < nk; i++)
                {
                    var o = k0[i];
                    var s = k1[i];
                    d0[o] = s;
                }
                var t0 = sw.Elapsed.TotalSeconds / nk;

                sw.Restart();//insertion test - string
                for (int i = 0; i < nk; i++)
                {
                    var s = k1[i];
                    var u = k2[i];
                    d1[s] = s;
                }
                var t1 = sw.Elapsed.TotalSeconds / nk;

                sw.Restart();//insertion test - uint
                for (int i = 0; i < nk; i++)
                {
                    var s = k1[i];
                    var u = k2[i];
                    d2[u] = s;
                }
                var t2 = sw.Elapsed.TotalSeconds / nk;

                sw.Restart();//insertion test - hash
                for (int i = 0; i < nk; i++)
                {
                    var s = k1[i];
                    var u = k3[i];
                    d3[u] = s;
                }
                var t3 = sw.Elapsed.TotalSeconds / nk;

                sw.Restart();//lookup test - object
                for (int i = 0; i < nl; i++)
                {
                    var ki = l1[i];
                    var ko = k0[ki];
                    var s = d0[ko];
                }
                var t4 = sw.Elapsed.TotalSeconds / nl;

                sw.Restart();//lookup test - string
                for (int i = 0; i < nl; i++)
                {
                    var ki = l1[i];
                    var ks = k1[ki];
                    var s = d1[ks];
                }
                var t5 = sw.Elapsed.TotalSeconds / nl;

                sw.Restart();//lookup test - uint
                for (int i = 0; i < nl; i++)
                {
                    var ki = l1[i];
                    var ku = k2[ki];
                    var s = d2[ku];
                }
                var t6 = sw.Elapsed.TotalSeconds / nl;

                sw.Restart();//lookup test - hash
                for (int i = 0; i < nl; i++)
                {
                    var ki = l1[i];
                    var ku = k3[ki];
                    var s = d3[ku];
                }
                var t7 = sw.Elapsed.TotalSeconds / nl;


                inssb.AppendFormat("obj:{0}   str:{1}   int:{2}   hash:{3}", t0, t1, t2, t3);
                inssb.AppendLine();
                getsb.AppendFormat("obj:{0}   str:{1}   int:{2}   hash:{3}", t4, t5, t6, t7);
                getsb.AppendLine();
            }

            var results = inssb.ToString() + getsb.ToString();
            //MessageBox.Show(results);

            //results:
            //for nk=100; nl=1000000; kmaxl=23  (debug mode - but release mode is slightly better overall with same trends) 
            //obj: 3.51E-07   str: 1.24E-07   int:4.37E-07
            //obj: 2.29E-07   str: 1.43E-07   int:9.7E-08
            //obj: 1.14E-07   str: 7.6E-08    int:5.8E-08
            //obj: 1.09E-07   str: 7.1E-08    int:5.5E-08
            //obj: 4.07E-07   str: 1.74E-07   int:1.28E-07
            //obj: 1.56E-07   str: 9.8E-08    int:6.1E-08
            //obj: 2.09E-07   str: 1.29E-07   int:9.5E-08
            //obj: 2.23E-07   str: 1.3E-07    int:1.08E-07
            //obj: 2.73E-07   str: 1.5E-07    int:1.58E-07
            //obj: 5.28E-07   str: 4.26E-07   int:2.73E-07
            //obj: 2.45954E-08   str: 3.96909E-08   int:1.77249E-08
            //obj: 2.23988E-08   str: 3.55666E-08   int:1.45588E-08
            //obj: 2.2375E-08    str: 3.63353E-08   int:1.41987E-08
            //obj: 2.14326E-08   str: 3.536E-08     int:1.37141E-08
            //obj: 2.08074E-08   str: 3.4744E-08    int:1.34219E-08
            //obj: 2.09936E-08   str: 3.48983E-08   int:1.2851E-08
            //obj: 2.13204E-08   str: 3.43224E-08   int:2.02133E-08
            //obj: 2.50838E-08   str: 3.57301E-08   int:1.38575E-08
            //obj: 2.36291E-08   str: 4.29591E-08   int:1.29782E-08
            //obj: 2.26432E-08   str: 3.86678E-08   int:1.8192E-08
            //
            //observations:
            //string performance decreases as the length of the string increases.
            //string time about 2.1x the uint time, for short strings (5-10 chars)
            //string time about 5.5x the uint time, for longer strings (50-230 chars)
            //object time about 1.5x the uint time
            //insert is ~5x slower than lookup
            //object and short strings are similar for insert, but uint faster
            //about 100k int lookups per millisecond (on release build)
            //about 60k object lookups per millisecond
            //about 30k string lookups per millisecond
            //
            //conclusion:
            //int is always the fastest.
            //ok to use string keys? but keep them short
            //-maybe try a custom HashString struct with the cached uint hash..?


        }

    }
}
