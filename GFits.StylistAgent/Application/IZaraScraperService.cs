using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;

namespace GFits.StylistAgent.Application
{
    public interface IZaraScraperService
    {
        Task<Product?> ScrapeAsync(string url, CancellationToken cancellationToken = default);
    }
}
