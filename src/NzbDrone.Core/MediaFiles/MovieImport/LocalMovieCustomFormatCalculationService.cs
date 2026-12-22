using System.Collections.Generic;
using System.IO;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.MovieImport;

public interface ILocalMovieCustomFormatCalculationService
{
    public List<CustomFormat> ParseMovieCustomFormats(LocalMovie localMovie);
    public void UpdateMovieCustomFormats(LocalMovie localMovie);
}

public class LocalMovieCustomFormatCalculationService : ILocalMovieCustomFormatCalculationService
{
    private readonly IBuildFileNames _fileNameBuilder;
    private readonly ICustomFormatCalculationService _formatCalculator;

    public LocalMovieCustomFormatCalculationService(IBuildFileNames fileNameBuilder, ICustomFormatCalculationService formatCalculator)
    {
        _fileNameBuilder = fileNameBuilder;
        _formatCalculator = formatCalculator;
    }

    public List<CustomFormat> ParseMovieCustomFormats(LocalMovie localMovie)
    {
        var fileNameUsedForCustomFormatCalculation = BuildFileName(localMovie, out _);

        // krzw(grabbed-release-title): the title ladder on top of upstream's renamed file name
        return _formatCalculator.ParseCustomFormatForScoring(localMovie, fileNameUsedForCustomFormatCalculation);
    }

    public void UpdateMovieCustomFormats(LocalMovie localMovie)
    {
        var fileNameUsedForCustomFormatCalculation = BuildFileName(localMovie, out var namingCustomFormats);

        // krzw(grabbed-release-title): CustomFormats is the scoring ladder, so the list and CustomFormatScore
        // always agree; naming keeps the legacy list on its own property (MovieFileMovingService reads it).
        localMovie.NamingCustomFormats = namingCustomFormats;
        localMovie.CustomFormats = _formatCalculator.ParseCustomFormatForScoring(localMovie, fileNameUsedForCustomFormatCalculation);
        localMovie.FileNameUsedForCustomFormatCalculation = fileNameUsedForCustomFormatCalculation;
        localMovie.CustomFormatScore = localMovie.Movie.QualityProfile?.CalculateCustomFormatScore(localMovie.CustomFormats) ?? 0;

        localMovie.OriginalFileNameCustomFormats = _formatCalculator.ParseCustomFormatForScoring(localMovie, Path.GetFileName(localMovie.Path));
        localMovie.OriginalFileNameCustomFormatScore = localMovie.Movie.QualityProfile?.CalculateCustomFormatScore(localMovie.OriginalFileNameCustomFormats) ?? 0;
    }

    // krzw(grabbed-release-title): the {Custom Formats} token of the predicted name is rendered from the
    // legacy ladder of the file as it will be stored, and the same list is handed to the mover through
    // LocalMovie.NamingCustomFormats, so the name predicted here is the name the import writes and the
    // name Rename Files computes afterwards.
    private string BuildFileName(LocalMovie localMovie, out List<CustomFormat> namingCustomFormats)
    {
        var movieFile = localMovie.ToMovieFile();

        namingCustomFormats = _formatCalculator.ParseCustomFormat(movieFile, localMovie.Movie);

        return _fileNameBuilder.BuildFileName(localMovie.Movie, movieFile, null, namingCustomFormats);
    }
}
