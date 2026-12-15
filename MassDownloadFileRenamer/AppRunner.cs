using DoenaSoft.AbstractionLayer.IOServices;
using DoenaSoft.AbstractionLayer.UI.Contracts;
using DoenaSoft.DownloadRenamer;
using System.Diagnostics;
using SIO = System.IO;

namespace DoenaSoft.MassDownloadFileRenamer;

internal sealed class AppRunner
{
    private readonly IEpisodeRenamer _episodeRenamer;

    private readonly FileRenamer _fileRenamer;

    private readonly string _sourceFolder;

    private readonly string _extension;

    private readonly IInteraction _interaction;

    [DebuggerStepThrough]
    internal AppRunner(IEpisodeRenamer episodeRenamer
        , FileRenamer fileRenamer
        , string sourceFolder
        , string extension
        , IInteraction interaction)
    {
        _episodeRenamer = episodeRenamer;

        _fileRenamer = fileRenamer;

        _sourceFolder = sourceFolder;

        _extension = extension;

        _interaction = interaction;
    }

    internal void Run(IRenameQueue renameQueue)
    {
        var files = renameQueue.IOServices.Folder.GetFiles(_sourceFolder, $"*{_extension}", SIO.SearchOption.TopDirectoryOnly)
            .ToList();

        try
        {
            renameQueue.Initialize();

            _episodeRenamer.Rename(files);

            _interaction.WriteLine("Confirm renames? (y/n)");

            var confirm = _interaction.ReadLine();

            if (confirm?.ToLower() != "y")
            {
                _interaction.WriteLine("Operation cancelled.");
            }
            else
            {
                var count = _fileRenamer.Commit().SuccessCount;

                _interaction.WriteLine($"{count} renamed.");
            }
        }
        catch (Exception ex)
        {
            _interaction.WriteLine(ex.Message);
        }

        _interaction.WriteLine("Finished.");
        _interaction.ReadLine();
    }
}
