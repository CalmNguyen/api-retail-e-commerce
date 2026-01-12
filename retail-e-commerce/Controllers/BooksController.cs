using Microsoft.AspNetCore.Mvc;
using retail_e_commerce.Service;

namespace retail_e_commerce.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class BooksController : ControllerBase
    {
        private readonly IBooksClient _booksClient;
        public BooksController(IBooksClient booksClient)
        {
            _booksClient = booksClient;
        }
        [HttpPost]
        public async Task<PagedBooksResponse> Search(string q, string type = "Gutendex", string lang = "", int page = 1, int pageSize = 20, CancellationToken ct = default)
        {
            var res = await _booksClient.SearchAsync(type, q.Trim(), lang.Trim(), page, pageSize, ct);
            return res;
        }
    }
}
