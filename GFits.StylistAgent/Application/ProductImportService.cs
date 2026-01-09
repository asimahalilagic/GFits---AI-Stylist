using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GFits.StylistAgent.Application;

/// <summary>
/// Coordinates importing products from multiple external sources.
/// </summary>
public sealed class ProductImportService
{
    private readonly IReadOnlyCollection<IProductImportSource> _sources;

    public ProductImportService(IEnumerable<IProductImportSource> sources)
    {
        _sources = sources is IReadOnlyCollection<IProductImportSource> collection
            ? collection
            : new List<IProductImportSource>(sources ?? throw new ArgumentNullException(nameof(sources)));
    }

    /// <summary>
    /// Ensures products are imported from all configured sources.
    /// Implementations of <see cref="IProductImportSource"/> handle normalization and persistence.
    /// </summary>
    public async Task EnsureProductsImportedAsync(CancellationToken cancellationToken = default)
    {
        foreach (var source in _sources)
        {
            await source.ImportAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}



