using Chrono.Core;
using Huxy;
using NLog;
using Spectre.Console;

namespace Chrono.Helpers;

public static class ResultExtension
{
    public static void PrintFailures(this IResult errorResult)
    {
        var logger = LogManager.GetCurrentClassLogger();
        if (errorResult.Exception is YamlParsingException e)
        {
            PrintYamlException(e);
        }
        else
        {
            if (!string.IsNullOrEmpty(errorResult.Message))
            {
                AnsiConsole.WriteLine(errorResult.Message);
            }
        }

        if (logger.IsTraceEnabled && errorResult.Exception is not null)
        {
            AnsiConsole.WriteException(errorResult.Exception);
        }
    }

    private static void PrintYamlException(YamlParsingException e)
    {
        var omittedLinesAbove = e.Start.Line - e.SurroundingLines.Length;
        var omittedLinesBelow = e.FileLineLength - e.Start.Line - (e.SurroundingLines.Length - 1);

        AnsiConsole.MarkupLine(
            $"YAML parsing error for [underline grey93]{Markup.Escape(e.FileName)}[/] at line [grey93]{e.Start.Line}[/], column [grey93]{e.Start.Column}[/]");
        AnsiConsole.WriteLine("");
        if (e.Start.Line - 1 >= 0)
        {
            if (e.Start.Column - 1 != 0)
            {
                AnsiConsole.MarkupLine($"...");
                AnsiConsole.WriteLine("");
            }

            AnsiConsole.MarkupLine($"[grey70]{e.Start.Line - 1}[/] {Markup.Escape(e.SurroundingLines[0])}");
        }

        var errorLine = e.SurroundingLines[1];
        var start = Math.Min(Math.Max((int)e.Start.Column - 1, 0), errorLine.Length);
        // An error can end on a later line, then the rest of this line is marked.
        var end = e.End.Line == e.Start.Line
            ? Math.Min(Math.Max((int)e.End.Column - 1, start), errorLine.Length)
            : errorLine.Length;
        errorLine = Markup.Escape(errorLine.Substring(0, start)) +
                    "[RED]" + Markup.Escape(errorLine.Substring(start, end - start)) + "[/]" +
                    Markup.Escape(errorLine.Substring(end));
        var lineNumberString = $"{e.Start.Line} ";
        AnsiConsole.MarkupLine($"[grey70]{lineNumberString}[/]{errorLine}");
        AnsiConsole.MarkupLine(new string(' ', (int)e.Start.Column + lineNumberString.Length - 1) + "[RED]^[/]");


        if (e.Start.Line + 1 <= e.FileLineLength)
        {
            AnsiConsole.MarkupLine($"[grey70]{e.Start.Line + 1}[/] {Markup.Escape(e.SurroundingLines[2])}");

            if (e.Start.Column - 1 != e.FileLineLength)
            {
                AnsiConsole.WriteLine("");
                AnsiConsole.MarkupLine($"... +{omittedLinesBelow} lines");
            }
        }

        AnsiConsole.WriteLine("");
        AnsiConsole.MarkupLine("[grey70]Full error message:[/]");
        AnsiConsole.WriteLine(e.Message);
    }
}