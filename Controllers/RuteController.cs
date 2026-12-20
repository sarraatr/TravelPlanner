using Microsoft.AspNetCore.Mvc;
using Neo4j.Driver;
using TravelPlannerAPI.Models;

namespace TravelPlannerAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RuteController : ControllerBase
{
    private readonly IDriver _driver;

    public RuteController(IDriver driver)
    {
        _driver = driver;
    }

    [HttpGet]
    public async Task<ActionResult<List<RutaModel>>> PronadjiRute([FromQuery] string od, [FromQuery] string doGrada)
    {
        const string query = @"
            MATCH path = (start:Grad {naziv: $od})-[:POVEZAN_SA*1..3]->(cilj:Grad {naziv: $doGrada})
            WHERE ALL(n IN nodes(path) WHERE single(m IN nodes(path) WHERE m = n))
            WITH path,
                 reduce(cena = 0.0, r IN relationships(path) | cena + r.cena) AS ukupnaCena,
                 reduce(vreme = 0, r IN relationships(path) | vreme + r.trajanjeMinuti) AS ukupnoVreme,
                 [n IN nodes(path) | n.naziv] AS gradovi,
                 [r IN relationships(path) | r.prevoz] AS prevoznaSredstva
            RETURN gradovi, prevoznaSredstva, ukupnaCena, ukupnoVreme, size(relationships(path)) - 1 AS brojPresedanja
            ORDER BY ukupnaCena ASC, ukupnoVreme ASC
            LIMIT 5";

        await using var session = _driver.AsyncSession();
        var cursor = await session.RunAsync(query, new { od, doGrada });

        var rute = await cursor.ToListAsync(record => new RutaModel
        {
            Gradovi = record["gradovi"].As<List<string>>(),
            PrevoznaSredstva = record["prevoznaSredstva"].As<List<string>>(),
            UkupnaCena = record["ukupnaCena"].As<double>(),
            UkupnoVremeMinuti = record["ukupnoVreme"].As<int>(),
            BrojPresedanja = record["brojPresedanja"].As<int>()
        });

        return Ok(rute);
    }
}