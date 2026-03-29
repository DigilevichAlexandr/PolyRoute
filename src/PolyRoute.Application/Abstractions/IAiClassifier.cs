using PolyRoute.Application.Models;

namespace PolyRoute.Application.Abstractions;

public interface IAiClassifier
{
    Task<ClassificationResult> ClassifyAsync(string messageText, CancellationToken cancellationToken = default);
}
