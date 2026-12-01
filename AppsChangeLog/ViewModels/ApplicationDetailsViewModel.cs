using AppsChangeLog.Models;
using AppEntity = AppsChangeLog.Models.Application;

namespace AppsChangeLog.ViewModels;

public class ApplicationDetailsViewModel
{
    public AppEntity Application { get; init; } = null!;
    public IReadOnlyList<ApplicationRelease> Releases { get; init; } = Array.Empty<ApplicationRelease>();
    public ApplicationRelease? LatestRelease => Releases
        .OrderByDescending(r => r.ReleaseDate).ThenByDescending(r => r.Id).FirstOrDefault();
}
