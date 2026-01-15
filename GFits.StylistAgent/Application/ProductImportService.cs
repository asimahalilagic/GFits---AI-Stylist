using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GFits.StylistAgent.Application;

public sealed class ProductImportService
{
    private readonly IReadOnlyCollection<IProductImportSource> _sources;

    public ProductImportService(IEnumerable<IProductImportSource> sources)
    {
        _sources = sources is IReadOnlyCollection<IProductImportSource> collection
            ? collection
            : new List<IProductImportSource>(sources ?? throw new ArgumentNullException(nameof(sources)));
    }

    public async Task EnsureProductsImportedAsync(CancellationToken cancellationToken = default)
    {
        foreach (var source in _sources)
        {
            await source.ImportAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
