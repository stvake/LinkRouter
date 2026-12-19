using System.Collections.ObjectModel;
using LinkRouter.Core.Application;
using LinkRouter.Core.Application.UseCases.ExcludedDomains;

namespace LinkRouter.App.ViewModels;

/// <summary>
/// The settings window's "Excluded sites" section: sites that get no
/// pre-selection unless a rule gives one. Every change is saved at once, then
/// the list is loaded again.
/// </summary>
public sealed class ExcludedSitesSectionViewModel : ViewModelBase
{
    private readonly ListExcludedDomainsQuery _listExcludedDomains;
    private readonly SetDomainExcludedCommand _setDomainExcluded;

    private string? _selectedExcludedDomain;
    private string _newExcludedDomain = "";
    private string? _excludeWarning;

    public ExcludedSitesSectionViewModel(
        ListExcludedDomainsQuery listExcludedDomains,
        SetDomainExcludedCommand setDomainExcluded)
    {
        _listExcludedDomains = listExcludedDomains;
        _setDomainExcluded = setDomainExcluded;

        Reload();
    }

    public ObservableCollection<string> ExcludedDomains { get; } = new();

    public string? SelectedExcludedDomain
    {
        get => _selectedExcludedDomain;
        set
        {
            if (SetField(ref _selectedExcludedDomain, value))
                OnPropertyChanged(nameof(CanRemoveExcludedDomain));
        }
    }

    public bool CanRemoveExcludedDomain => SelectedExcludedDomain is not null;

    /// <summary>What the user is typing into the "exclude a site" box.</summary>
    public string NewExcludedDomain
    {
        get => _newExcludedDomain;
        set => SetField(ref _newExcludedDomain, value);
    }

    /// <summary>Shown under the box when the typed text isn't a site, or a change couldn't be saved, or the list couldn't be read. Null = nothing to show.</summary>
    public string? ExcludeWarning
    {
        get => _excludeWarning;
        private set => SetField(ref _excludeWarning, value);
    }

    /// <summary>
    /// Excludes the typed site: a domain or a whole link, normalized the same
    /// way as clicked links (lowercase, without "www."), so it matches them.
    /// </summary>
    public void ExcludeNewDomain()
    {
        var domain = LinkParser.ParseDomain(NewExcludedDomain);
        if (domain is null)
        {
            ExcludeWarning = "Enter a site, like youtube.com, or a link to it.";
            return;
        }

        if (!SaveAttempt.Run(() => _setDomainExcluded.Handle(domain, excluded: true)))
        {
            ExcludeWarning = SaveAttempt.FailedMessage; // the typed text stays, to try again
            return;
        }

        NewExcludedDomain = "";
        Reload();
    }

    public void RemoveSelected()
    {
        if (SelectedExcludedDomain is not { } selected)
            return;

        var saved = SaveAttempt.Run(() => _setDomainExcluded.Handle(selected, excluded: false));
        Reload();
        if (!saved)
            ExcludeWarning = SaveAttempt.FailedMessage;
    }

    private void Reload()
    {
        ExcludedDomains.Clear();
        SelectedExcludedDomain = null;
        ExcludeWarning = null;

        try
        {
            foreach (var domain in _listExcludedDomains.Handle())
                ExcludedDomains.Add(domain);
        }
        catch (StorageException)
        {
            ExcludeWarning = "Couldn't read the excluded sites. Close the settings and open them again.";
        }
    }
}
