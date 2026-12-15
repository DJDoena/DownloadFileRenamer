using DoenaSoft.AbstractionLayer.IOServices;
using DoenaSoft.DownloadRenamer;
using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;

namespace DoenaSoft.MassDownloadFileRenamer;

internal static class Program
{
    private const string ShortName = "DiP";

    private const string ToolsFolder = @"N:\Fresh Downloads\!Tools";

    private const string TitleFile = @"D:\" + ShortName + ".csv";

    private const string SourceFolder = @"N:\Fresh Downloads\" + ShortName;

    private const bool UseTvdb = true;

    private const string Extension = ".mkv";

    private const string Resolution = "720";

    private const bool GermanAudio = true;

    //S01E01
    private static readonly Regex _fileNameRegex = new("S(?'Season'[0-1][0-9])E(?'Episode'[0-9][0-9])(E(?'Episode2'[0-9][0-9]))?", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    //1x01
    //private static readonly Regex _fileNameRegex = new("(?'Season'[0-1]?[0-9])x(?'Episode'[0-3][0-9])(x(?'Episode2'[0-9][0-9]))?", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    //-101
    //private static readonly Regex _fileNameRegex = new("-(?'Season'[0-1]?[0-9])(?'Episode'[0-3][0-9])", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    //- 101 -
    //private static readonly Regex _fileNameRegex = new("- (?'Season'[0-1]?[0-9])(?'Episode'[0-5][0-9]) -", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    //101
    //private static readonly Regex _fileNameRegex = new("(?'Season'[0-1]?[0-9])(?'Episode'[0-3][0-9])", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static void Main()
    {
        var interaction = new Interaction();

        interaction.WriteLine($"v{Assembly.GetExecutingAssembly().GetName().Version}");

        Debugger.Launch();

        if (!TitleReader.GetEpisodeTitles(TitleFile, UseTvdb, out var episodeTitles))
        {
            interaction.WriteLine("Aborted.");
            interaction.ReadLine();

            return;
        }

        var renameQueue = new RenameQueue(logger: new ConsoleLogger());

        var actualRenamer = new FileRenamer(renameQueue);

        var showName = (new Helper(ToolsFolder))
            .ReadNames()
            .First(n => n.ShortName == ShortName);

        var renamer = new Renamer(actualRenamer
            , _fileNameRegex
            , episodeTitles
            , showName
            , Resolution
            , GermanAudio
            , interaction);
        
        //var renamer = new SequentialRenamer(actualRenamer, episodeTitles, showName, Resolution, GermanAudio);

        (new AppRunner(renamer
            , actualRenamer
            , SourceFolder
            , Extension
            , interaction))
            .Run(renameQueue);
    }
}