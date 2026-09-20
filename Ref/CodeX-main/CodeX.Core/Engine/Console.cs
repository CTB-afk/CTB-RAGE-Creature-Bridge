using CodeX.Core.Utilities;
using System;
using System.Collections.Generic;
using System.Text;

namespace CodeX.Core.Engine
{
    public class Console
    {
        private List<ConsoleMessage> Log = new List<ConsoleMessage>();
        private object SyncRoot = new object();


        public event EventHandler<ConsoleMessage> OnMessage;

        private static Console ActiveConsole;

        private static Command LogCommand = Commands.Register("Log", "Output the current message log", GetAllActiveMessagesStr);
        private static Command LogFileCommand = Commands.Register("LogFile", "Output the current message log to a file", CreateLogFile);
        private static Command ClearLogCommand = Commands.Register("ClearLog", "Clear the current message log", ClearAllActiveMessages);


        public Console()
        {
            if (ActiveConsole == null)
            {
                ActiveConsole = this;
            }
        }

        public static void Clear()
        {
            if (ActiveConsole != null)
            {
                ActiveConsole.ClearProc();
            }
        }
        public static void Write(object source, string message)
        {
            if (ActiveConsole != null)
            {
                ActiveConsole.WriteProc(source, message);
            }
        }
        public static void Write(CodeXCore core, object source, string message)
        {
            if (core != null)
            {
                core.Console.WriteProc(source, message);
            }
            else if (ActiveConsole != null)
            {
                ActiveConsole.WriteProc(source, message);
            }
        }

        private void WriteProc(object source, string message)
        {
            var cm = new ConsoleMessage(source, message);

            lock (SyncRoot)
            {
                Log.Add(cm);
            }

            if (OnMessage != null)
            {
                OnMessage(source, cm);
            }
        }
        private void ClearProc()
        {
            lock (SyncRoot)
            {
                Log.Clear();
            }
        }


        public void UserInput(CodeXCore core, string message)
        {

            try
            {
                if (string.IsNullOrEmpty(message)) return;
                var words = message.Split(new[] { ' ', '=', ':', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                var cmd = "";
                bool setcmd = false;
                var args = new List<string>();
                for (int i = 0; i < words.Length; i++)
                {
                    var word = words[i].Trim();
                    if (string.IsNullOrEmpty(word)) continue;
                    if (string.IsNullOrEmpty(cmd))
                    {
                        if (word.StartsWith("/")) word = word.Substring(1);
                        switch (word)
                        {
                            case "get": break;
                            case "set": setcmd = true; break;
                            default:
                                cmd = word;
                                break;
                        }
                    }
                    else
                    {
                        args.Add(word);
                    }
                }

                var cmdl = cmd.ToLowerInvariant();
                var argsa = args.ToArray();

                if (Settings.ConsoleTrySetOrGet(core, cmdl, argsa, setcmd))
                { }
                else if (Commands.ConsoleTryExecute(core, cmdl, argsa))
                { }
                else if (Statistics.ConsoleTryGet(core, cmdl))
                { }
                else
                {
                    Write(core, "Command not recognised", message);
                }
            }
            catch (Exception ex)
            {
                Write(core, "Error", "Error processing input:\r\n" + ex.ToString());
            }

        }


        public ConsoleMessage[] GetAllMessages()
        {
            lock (SyncRoot)
            {
                return Log.ToArray();
            }
        }
        public string GetAllMessagesStr()
        {
            var log = GetAllMessages();
            var sb = new StringBuilder();
            foreach (var msg in log)
            {
                if (sb.Length > 0) sb.AppendLine();
                sb.Append(msg.ToString());
            }
            return sb.ToString();
        }
        public static string GetAllActiveMessagesStr()
        {
            if (ActiveConsole != null)
            {
                return ActiveConsole.GetAllMessagesStr();
            }
            return "(No log available!)";
        }
        public static string ClearAllActiveMessages()
        {
            Clear();
            return "Log cleared.";
        }
        public static string CreateLogFile()
        {
            var log = GetAllActiveMessagesStr();
            var dtstr = DateTime.Now.ToString("yyyyMMddHHmmss");
            var fn = $"CodeX.log.{dtstr}.txt";
            var fp = StartupUtil.GetFilePath(fn);
            StartupUtil.SaveString(fn, log);
            return $"Saved {fp}";
        }
    }

    public struct ConsoleMessage
    {
        public object Source;
        public string Message;

        public ConsoleMessage(object source, string message)
        {
            Source = source;
            Message = message;
        }
        public override string ToString()
        {
            if (Source == null) return Message;
            return Source.ToString() + ": " + Message;
        }
    }

}
