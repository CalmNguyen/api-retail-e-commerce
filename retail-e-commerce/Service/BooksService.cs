using retail_e_commerce.Common;
using retail_e_commerce.DTOs.Books;
using retail_e_commerce.DTOs.Logs;

namespace retail_e_commerce.Service
{
    public interface IBooksClient
    {
        Task<PagedBooksResponse> SearchAsync(string type, string q, string lang, int page, int pageSize, CancellationToken ct);
    }
    public class BooksClient : GatewayHelperConnect, IBooksClient
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly IConfiguration _config;
        private readonly ICacheService _cache;

        public BooksClient (IHttpClientFactory httpFactory, IConfiguration config, ICacheService cache) : base(httpFactory)
        {
            _httpFactory = httpFactory;
            _config = config;
            _cache = cache;
        }
        public async Task<PagedBooksResponse> SearchAsync(string type, string q, string lang, int page, int pageSize, CancellationToken ct)
        {
            if (page <= 0) page = 1;
            if (pageSize <= 0) pageSize = 20;
            if (pageSize > 40) pageSize = 40; // Google Books maxResults <= 40

            var startIndex = (page - 1) * pageSize;

            // ✅ BUGFIX: cache key trước đó: $"gbooks:{q}:{page}:{pageSize}lang" (thiếu dấu, dính text)
            var key = $"gbooks:v1:q={Normalize(q)}:p={page}:ps={pageSize}:lang={lang?.Trim().ToLowerInvariant()}";
            var result = await _cache.GetOrCreateAsync(key, () => SearchBooksCacheAsync(type, startIndex, lang, q, page, pageSize, ct), 60*24);
            return result;
        }
        private async Task<PagedBooksResponse> SearchBooksCacheAsync(string type, int startIndex, string lang, string q, int page, int pageSize, CancellationToken ct)
        {
            return await SearchGutendexAsync(q, page, pageSize);
        }
        private async Task<PagedBooksResponse> SearchGutendexAsync(string q, int page, int pageSize)
        {
            var res = await CallApiAsync<object, LogRequestBase, GutendexResponse>("GET", new { }, $"books?search={q}&page={page}", "GutendexBooks");
            var data = res.Item2;

            var items = data?.Results?.Select(v =>
            {
                string? thumb = v.Formats.GetValueOrDefault("image/jpeg");

                return new BookItemDto(
                    Id: v.Id.ToString(),
                    Title: v.Title,
                    Authors: v.Authors?.Select(a => a.Name).ToArray() ?? Array.Empty<string>(),
                    Thumbnail: thumb,
                    Language: v.Languages?.FirstOrDefault() ?? "",
                    InfoLink: "",
                    Description: v.Summaries.FirstOrDefault(),

                    PageCount: page,
                    Categories: Array.Empty<string>(),
                    IsEbook: true,
                    Saleability: "FREE_EBOOK",
                    ListPriceAmount: 0,
                    ListPriceCurrency: "",
                    RetailPriceAmount: 0,
                    RetailPriceCurrency: "",

                    EpubAvailable: false,
                    PdfAvailable: false,
                    Viewability: "",
                    TtsAllowed: true,

                    PreviewLink: v.Formats.GetValueOrDefault("text/plain; charset=us-ascii"),
                    BuyLink: ""
                );
            });

            var result = new PagedBooksResponse(
                TotalItems: data?.Count ?? 0,
                Page: page,
                PageSize: pageSize,
                Items: items
            );
            return result;
        }
        private static string Normalize(string s)
        {
            s = (s ?? string.Empty).Trim().ToLowerInvariant();
            // gọn khoảng trắng
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\s+", " ");
            return s;
        }

    }
    public record BookItemDto
    (
        string Id,
        string Title,
        string[] Authors,
        string? Thumbnail,
        string Language,
        string? InfoLink,
        string? Description,

        // Extra for modal
        int? PageCount,
        string[] Categories,
        bool IsEbook,
        string? Saleability,  // FOR_SALE, FREE, NOT_FOR_SALE...
        decimal? ListPriceAmount,
        string? ListPriceCurrency,
        decimal? RetailPriceAmount,
        string? RetailPriceCurrency,

        bool EpubAvailable,
        bool PdfAvailable,
        string? Viewability,  // SAMPLE, PARTIAL, ...
        bool TtsAllowed,

        string? PreviewLink,  // volumeInfo.previewLink or accessInfo.webReaderLink
        string? BuyLink       // saleInfo.buyLink
    );

    public record PagedBooksResponse
    (
        int TotalItems,
        int Page,
        int PageSize,
        IEnumerable<BookItemDto> Items
    );
}
