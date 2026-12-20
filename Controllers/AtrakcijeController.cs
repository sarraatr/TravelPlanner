using Microsoft.AspNetCore.Mvc;
using Neo4j.Driver;
using TravelPlannerAPI.Models;

namespace TravelPlannerAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AtrakcijeController: ControllerBase
{
    private readonly IDriver _driver;

    public AtrakcijeController(IDriver driver)
    {
        _driver=driver;
    }

    [HttpGet("preporuke")]
    public async Task<ActionResult<List<AtrakcijaPreporukaModel>>> GetPreporuke(
        [FromQuery]string korisnikId="user-1",
        [FromQuery]string grad="Rim",
        [FromQuery]double maxCena=100.0)
    {
        const string query=@"
        MATCH (a:Atrakcija)-[:NALAZI_SE_U]->(g:Grad{naziv: $grad})
        MATCH (a)-[:PRIPADA_KATEGORIJI]->(i:Interesovanje)
        WHERE a.cenaUlaznice <= $maxCena
        OPTIONAL MATCH (u:Korisnik {id: $korisnikId})-[v:VOLI]->(i)
        OPTIONAL MATCH (slican:Korisnik)-[p:POSETIO]->(a)
        WHERE slican.id <> $korisnikId
        WITH a, i.naziv AS kategorija,
             coalesce(v.tezina,0) AS tezinaInteresovanja,
             avg(coalesce(p.ocena,0)) AS ocenaSlicnih
        RETURN a.id AS id,
               a.naziv AS naziv,
               kategorija,
               a.cenaUlaznice AS cenaUlaznice,
               a.trajanjeSati AS trajanjeSati,
               a.ocena AS ocena,
               (tezinaInteresovanja*2.0 + ocenaSlicnih + a.ocena) AS skorPreporuke
        ORDER BY skorPreporuke DESC";

        await using var session=_driver.AsyncSession();
        var cursor=await session.RunAsync(query, new { korisnikId,grad,maxCena});
        var lista=await cursor.ToListAsync(record=> new AtrakcijaPreporukaModel
        {
            Id=record["id"].As<string>(),
            Naziv=record["naziv"].As<string>(),
            Kategorija=record["kategorija"].As<string>(),
            CenaUlaznice=record["cenaUlaznice"].As<double>(),
            TrajanjeSati=record["trajanjeSati"].As<double>(),
            Ocena=record["ocena"].As<double>(),
            SkorPreporuke=Math.Round(record["skorPreporuke"].As<double>(),2)
        });
        return Ok(lista);
    }
}