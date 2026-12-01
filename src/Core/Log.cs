using System;
using System.Globalization;

namespace PhotoshopPatch.Core;

public enum Level { Trace, Info, Warn, Fail }

/// <summary>
/// Console logger. Deliberately dumb: the patcher runs for ~4 seconds and then exits,
/// a logging framework would be more setup than the tool itself.
/// </summary>
public static class Log
{
    private static readonly object Gate = new();

    public static bool Quiet { get; set; }

    public static void Write(Level level, string message)
    {
        if (Quiet && level < Level.Warn) return;

        lock (Gate)
        {
            var previous = Console.ForegroundColor;
            Console.ForegroundColor = level switch
            {
                Level.Trace => ConsoleColor.DarkGray,
                Level.Info => ConsoleColor.Gray,
                Level.Warn => ConsoleColor.Yellow,
                Level.Fail => ConsoleColor.Red,
                _ => previous
            };

            var tag = level switch
            {
                Level.Trace => "trace",
                Level.Info => "  ok ",
                Level.Warn => "warn ",
                Level.Fail => " fail",
                _ => "     "
            };

            Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"[{tag}] {message}"));
            Console.ForegroundColor = previous;
        }
    }

    public static void Trace(string m) => Write(Level.Trace, m);
    public static void Info(string m) => Write(Level.Info, m);
    public static void Warn(string m) => Write(Level.Warn, m);
    public static void Fail(string m) => Write(Level.Fail, m);
}
