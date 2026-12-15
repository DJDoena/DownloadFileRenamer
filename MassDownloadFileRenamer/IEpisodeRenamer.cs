using DoenaSoft.AbstractionLayer.IOServices;

namespace DoenaSoft.MassDownloadFileRenamer;

internal interface IEpisodeRenamer
{
    void Rename(IEnumerable<IFileInfo> files);
}
