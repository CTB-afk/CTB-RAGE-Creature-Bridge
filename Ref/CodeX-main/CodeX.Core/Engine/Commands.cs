using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Core.Engine
{
    public class Commands
    {
        public static Dictionary<string, Command> AllCommands = new Dictionary<string, Command>();

        private static Command CommandsCommand = Register("Commands", "", GetAllCommands);
        private static Command GarbageCommand = Register("GC", "Collect Garbage", CollectGarbage);


        public static Command Register(string name, string info, Func<string[], string> func, Game game = null)
        {
            return RegisterProc(name, info, func, game);
        }
        public static Command Register(string name, string info, Func<string> func, Game game = null)
        {
            return RegisterProc(name, info, func, game);
        }
        public static Command Register(string name, string info, Action<string[]> func, Game game = null)
        {
            return RegisterProc(name, info, func, game);
        }
        public static Command Register(string name, string info, Action func, Game game = null)
        {
            return RegisterProc(name, info, func, game);
        }
        private static Command RegisterProc(string name, string info, object func, Game game)
        {
            var namel = name.ToLowerInvariant();

            if (AllCommands.TryGetValue(namel, out Command excommand))
            {
                if (excommand.Func == func)//allow existing command to get replaced by a new one, if the func is different
                {
                    return excommand;
                }
            }

            var command = new Command(name, info, func, game);

            AllCommands[namel] = command;

            //Console.Write("Command", command.ToString());

            return command;
        }

        public static bool ConsoleTryExecute(CodeXCore core, string name, string[] args)
        {
            if (AllCommands.TryGetValue(name, out var command))
            {
                var result = command.Execute(args);
                if (!string.IsNullOrEmpty(result))
                {
                    Console.Write(core, command.Name, result);
                }
                return true;
            }
            return false;
        }
        public static string TryExecute(string name, params string[] args)
        {
            if (AllCommands.TryGetValue(name?.ToLowerInvariant(), out var command))
            {
                var result = command.Execute(args);
                return result;
            }
            return null;
        }
        public static void CleanupGameCommands()
        {
            //remove any commands that have a parent Game, to allow games to be garbage collected
            var remlist = new List<string>();
            foreach (var kvp in AllCommands)
            {
                if (kvp.Value.Game != null)
                {
                    remlist.Add(kvp.Key);
                }
            }
            foreach (var rem in remlist)
            {
                AllCommands.Remove(rem);
            }
        }

        private static string GetAllCommands()
        {
            var sb = new StringBuilder();
            foreach (var kvp in AllCommands)
            {
                sb.AppendLine();
                sb.Append(" ");
                sb.Append(kvp.Value.Name);
            }
            return sb.ToString();
        }
        private static string CollectGarbage()
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, true, true);
            return "Garbage collected.";
        }
    }



    public class Command
    {
        public string Name;
        public string Info;
        public object Func;
        public Game Game;

        public Command(string name, string info, object func, Game game)
        {
            Name = name;
            Info = info;
            Func = func;
            Game = game;
        }

        public string Execute(params string[] args)
        {
            if (Func != null)
            {
                try
                {
                    if (Func is Func<string[], string> f1)
                    {
                        return f1(args);
                    }
                    if (Func is Func<string> f2)
                    {
                        return f2();
                    }
                    if (Func is Action<string[]> a1)
                    {
                        a1(args);
                        return null;
                    }
                    if (Func is Action a2)
                    {
                        a2();
                        return null;
                    }
                }
                catch (Exception ex)
                {
                    return ex.ToString();
                }
            }
            return null;
        }

        public override string ToString()
        {
            return Name;
        }


        public static string Execute(CodeXCore core, string cmd, params string[] args)
        {
            if (string.IsNullOrEmpty(cmd)) return null;
            var cmdl = cmd.ToLowerInvariant();
            if (Commands.AllCommands.TryGetValue(cmdl, out Command command))
            {
                var res = command.Execute(args);
                if (!string.IsNullOrEmpty(res))
                {
                    Console.Write(core, command.Name, res);
                }
                return res;
            }
            return null;
        }

    }


}
