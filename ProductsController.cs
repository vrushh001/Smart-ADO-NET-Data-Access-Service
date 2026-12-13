using Microsoft.AspNetCore.Mvc;
using SmartAdoNetApi.Models;
using SmartAdoNetApi.Services;

namespace SmartAdoNetApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController : ControllerBase
{
    private readonly ProductService _service;

    public ProductsController(ProductService service) => _service = service;

    /// <summary>Returns all products (cached in memory).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<Product>), StatusCodes.Status200OK)]
    public ActionResult<IEnumerable<Product>> GetAll() => Ok(_service.GetAll());

    /// <summary>Returns one product (cached in memory).</summary>
    [HttpGet("{id:int}")]
    public ActionResult<Product> GetById(int id)
    {
        var product = _service.GetById(id);
        return product is null ? NotFound(new { message = "Product not found." }) : Ok(product);
    }

    /// <summary>Creates a product and audit record in one SQL transaction.</summary>
    [HttpPost]
    public ActionResult<Product> Create(ProductCreateRequest request)
    {
        var product = _service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, ProductUpdateRequest request) =>
        _service.Update(id, request) ? NoContent() : NotFound(new { message = "Product not found." });

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id) =>
        _service.Delete(id) ? NoContent() : NotFound(new { message = "Product not found." });

    /// <summary>Returns products as a disconnected DataSet/DataTable result.</summary>
    [HttpGet("datatable")]
    public IActionResult GetDataTable()
    {
        var dataSet = _service.GetAllDataSet();
        return Ok(dataSet.Tables["Products"]);
    }
}
