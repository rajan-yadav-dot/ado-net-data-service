using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using AdoNetDataService.Models;
using AdoNetDataService.Repositories;

namespace AdoNetDataService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private const string CacheKey = "all_products";
        private readonly ProductRepository _repo;
        private readonly IMemoryCache _cache;
        private readonly TimeSpan _cacheExpiry;

        public ProductsController(ProductRepository repo, IMemoryCache cache, IConfiguration config)
        {
            _repo = repo;
            _cache = cache;
            // expiry appsettings.json se aata hai (configurable)
            int seconds = config.GetValue<int>("Cache:ExpirationSeconds", 60);
            _cacheExpiry = TimeSpan.FromSeconds(seconds);
        }

        // 1) GET api/products  (cache ke saath)
        [HttpGet]
        public IActionResult GetAll()
        {
            if (!_cache.TryGetValue(CacheKey, out List<Product>? products))
            {
                products = _repo.GetAll();
                _cache.Set(CacheKey, products, _cacheExpiry);
            }
            return Ok(products);
        }

        // 2) GET api/products/5
        [HttpGet("{id:int}")]
        public IActionResult GetById(int id)
        {
            var product = _repo.GetById(id);
            return product is null ? NotFound(new { message = "Product not found" }) : Ok(product);
        }

        // 3) POST api/products
        [HttpPost]
        public IActionResult Create([FromBody] Product product)
        {
            int newId = _repo.Add(product);
            product.Id = newId;
            _cache.Remove(CacheKey); // data badla, purana cache hatao
            return CreatedAtAction(nameof(GetById), new { id = newId }, product);
        }

        // 4) PUT api/products/5
        [HttpPut("{id:int}")]
        public IActionResult Update(int id, [FromBody] Product product)
        {
            product.Id = id;
            if (!_repo.Update(product))
                return NotFound(new { message = "Product not found" });
            _cache.Remove(CacheKey);
            return NoContent();
        }

        // 5) DELETE api/products/5
        [HttpDelete("{id:int}")]
        public IActionResult Delete(int id)
        {
            if (!_repo.Delete(id))
                return NotFound(new { message = "Product not found" });
            _cache.Remove(CacheKey);
            return NoContent();
        }

        // 6) GET api/products/report  (disconnected model: DataSet)
        [HttpGet("report")]
        public IActionResult Report()
        {
            DataSet ds = _repo.GetProductsDataSet();
            var rows = ds.Tables["Products"]!.Rows.Cast<DataRow>()
                .Select(r => new
                {
                    Id = (int)r["Id"],
                    Name = (string)r["Name"],
                    Price = (decimal)r["Price"],
                    Stock = (int)r["Stock"]
                });
            return Ok(rows);
        }

        // 7) POST api/products/order  (transaction)
        [HttpPost("order")]
        public IActionResult PlaceOrder([FromBody] OrderRequest request)
        {
            bool success = _repo.PlaceOrder(request.ProductId, request.Quantity);
            if (!success)
                return BadRequest(new { message = "Stock kam hai ya product nahi mila" });
            _cache.Remove(CacheKey); // stock badla
            return Ok(new { message = "Order placed successfully" });
        }
    }

    public record OrderRequest(int ProductId, int Quantity);
}
