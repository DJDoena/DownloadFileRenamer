using DoenaSoft.AbstractionLayer;
using DoenaSoft.AbstractionLayer.IOServices;
using System.Diagnostics;

namespace DoenaSoft.DownloadRenamer;

public sealed class FileRenamer
{
    private readonly IRenameQueue _renameQueue;

    private readonly EpisodeInfoCreator _nfoCreator;

    private readonly List<Action> _pendingFileWrites;

    private IIOServices IOServices
    {
        [DebuggerStepThrough]
        get => _renameQueue.IOServices;
    }

    [DebuggerStepThrough]
    public FileRenamer(IRenameQueue renameQueue)
    {
        _renameQueue = renameQueue;

        _nfoCreator = new(renameQueue.IOServices);

        _pendingFileWrites = [];
    }

    public void AddRename(EpisodeModel model)
    {
        var sourceFileInfo = this.IOServices.GetFile(model.SourceFileName);

        var targetFileName = this.IOServices.Path.Combine(sourceFileInfo.FolderName, model.TargetFileName);

        _renameQueue.Add(sourceFileInfo, targetFileName);

        var pendingFileWrites = new List<Action>();

        string title;
        if (!string.IsNullOrEmpty(model.FullEpisodeName))
        {
            title = model.FullEpisodeName;

            var titleFileName = targetFileName + ".title";

            this.AddCreateTitleFile(model, titleFileName, pendingFileWrites, title);
        }
        else
        {
            title = model.EpisodeName;
        }

        this.AddCreateNfoFile(model, targetFileName, pendingFileWrites, title);

        var partnerFilesSourceName = this.IOServices.Path.GetFileNameWithoutExtension(sourceFileInfo.Name);

        var partnerSourceFiles = sourceFileInfo.Folder.GetFiles($"{partnerFilesSourceName}*.*", SearchOption.TopDirectoryOnly);

        var partnerTargetFileNamePrefix = this.IOServices.Path.GetFileNameWithoutExtension(targetFileName);

        foreach (var partnerSourceFile in partnerSourceFiles)
        {
            if (this.IOServices.Path.GetFullPath(partnerSourceFile.FullName) == this.IOServices.Path.GetFullPath(sourceFileInfo.FullName))
            {
                continue;
            }

            var partnerTargetFileName = this.GetPartnerTargetFileName(partnerSourceFile, partnerFilesSourceName, partnerTargetFileNamePrefix);

            _renameQueue.Add(partnerSourceFile, partnerTargetFileName);
        }

        // Only remember the writes once everything was queued successfully.
        _pendingFileWrites.AddRange(pendingFileWrites);
    }

    private void AddCreateTitleFile(EpisodeModel model
        , string titleFileName
        , List<Action> pendingFileWrites
        , string title)
    {
        var airDate = model.AirDate;

        pendingFileWrites.Add(() => this.CreateTitleFile(titleFileName
            , airDate
            , title));
    }

    private void AddCreateNfoFile(EpisodeModel model
        , string targetFileName
        , List<Action> pendingFileWrites
        , string title)
    {
        var seriesShortName = model.ShowName.ShortName;

        var nfoAirDate = model.AirDate;

        var episodeNumber = model.EpisodeNumber;

        var tvdbId = model.TvdbId;

        pendingFileWrites.Add(() => _nfoCreator.Create(targetFileName
            , seriesShortName
            , title
            , nfoAirDate
            , episodeNumber
            , tvdbId));
    }

    /// <summary>
    /// Executes the queued renames and, only if they all succeeded, creates the .title and .nfo files.
    /// </summary>
    public IRenameResult Commit(RenameRollbackBehaviour rollbackBehaviour = RenameRollbackBehaviour.Automatic
        , IProgress<IRenameProgress> progress = null)
    {
        var pendingFileWrites = _pendingFileWrites.ToList();

        _pendingFileWrites.Clear();

        var result = _renameQueue.Commit(rollbackBehaviour, progress);

        if (result.Success)
        {
            foreach (var write in pendingFileWrites)
            {
                write();
            }
        }

        return result;
    }

    /// <summary>
    /// Discards all pending file writes and clears the rename queue.
    /// </summary>
    public void Clear()
    {
        _pendingFileWrites.Clear();

        _renameQueue.Clear();
    }

    private void CreateTitleFile(string titleFileName
        , string airDate
        , string title)
    {
        using var sw = this.IOServices.File.CreateText(titleFileName);

        if (!string.IsNullOrEmpty(airDate))
        {
            sw.Write(airDate);
            sw.Write(" ");
        }

        sw.WriteLine(title);
    }

    private string GetPartnerTargetFileName(IFileInfo partnerSourceFile
        , string partnerFilesSourceName
        , string partnerTargetFileNamePrefix)
    {
        var partnerTargetFileName = this.IOServices.Path.GetFileNameWithoutExtension(partnerSourceFile.Name);

        var partnerFileExtension = this.IOServices.Path.GetExtension(partnerSourceFile.Name);

        switch (partnerFileExtension)
        {
            case ".title":
            case ".nfo":
                {
                    return partnerSourceFile.FullName;
                }
        }

        if (partnerTargetFileName.Length == partnerFilesSourceName.Length)
        {
            partnerTargetFileName = partnerTargetFileName.Replace(partnerFilesSourceName, partnerTargetFileNamePrefix);
        }
        else
        {
            partnerTargetFileName = partnerTargetFileName.Replace(partnerFilesSourceName, $"{partnerTargetFileNamePrefix}.");
        }

        if (partnerTargetFileName.StartsWith($"{partnerTargetFileNamePrefix}.-"))
        {
            partnerTargetFileName = partnerTargetFileName.Replace($"{partnerTargetFileNamePrefix}.-", $"{partnerTargetFileNamePrefix}.");
        }

        partnerTargetFileName = this.IOServices.Path.Combine(partnerSourceFile.FolderName, $"{partnerTargetFileName}{partnerSourceFile.Extension}");

        return partnerTargetFileName;
    }
}