using System.Security.Cryptography.X509Certificates;
using System.Windows.Markup;
using Microsoft.AspNetCore.Mvc;
using Neo4j.Driver;
using TravelPlannerAPI.Models;

namespace TravelPlannerAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlanPutaController:ControllerBase
{
    private readonly IDriver _driver;

    public PlanPutaController(IDriver driver)
    {
        _driver=driver;
    }

//CREATE -kreiranje novog plana puta 
    [HttpPost]
    public async Task<IActionResult> KreirajPlan([FromBody]KreirajPlanModel plan)
    {
        const string query=@"
        MATCH(u:Korisnik{id: $korisnikId})
        CREATE(p:PlanPuta {id: randomUUID(),naziv: $naziv, ukupanBudzet: $ukupanBudzet})
        CREATE(u)-[:KREIRAO]->(p)
        RETURN p.id AS id, p.naziv AS naziv, p.ukupanBudzet AS budzet";

        await using var session=_driver.AsyncSession();
        var cursor=await session.RunAsync(query, new
        {
            korisnikId=plan.KorisnikId,
            naziv=plan.Naziv,
            ukupanBudzet=plan.UkupanBudzet

        });

        var record=await cursor.SingleOrDefaultAsync();
        if(record==null) return NotFound("Korisnik nije pronadjen.");

        return Ok(new
        {
            Id=record["id"].As<string>(),
            Naziv=record["naziv"].As<string>(),
            UkupanBudzet=record["budzet"].As<double>()
        });

    }

    //CREATE-dodavanje dana u plan(vezan za odredjeni grad)
    [HttpPost("{planId}/dani")]
    public async Task<IActionResult>DodajDan(string planId,[FromBody]DodajDanModel dan)
    {

        const string query=@"
        MATCH(p:PlanPuta {id: $planId}),(g:Grad {naziv: $gradNaziv})
        CREATE(d:Dan {id: randomUUID(),redniBroj: $redniBroj})
        CREATE(p)-[:SADRZI_DAN]->(d)
        CREATE(d)-[:BORAVI_U]->(g)
        RETURN d.id AS danId, d.redniBroj AS redniBroj,g.naziv AS grad";

        await using var session=_driver.AsyncSession();
        var cursor=await session.RunAsync(query, new
        {
            planId,
            gradNaziv=dan.GradNaziv,
            redniBroj=dan.RedniBroj
        });
        var record=await cursor.SingleOrDefaultAsync();
        if(record==null) return NotFound("Plan ili grad nisu pronadjeni.");
        return Ok(new
        {
            DanId=record["danId"].As<string>(),
            RedniBroj=record["redniBroj"].As<int>(),
            Grad=record["grad"].As<string>()
        });

       
        
       
    }

     [HttpPost("dani/{danId}/atrakcije")]
        public async Task<IActionResult> DodajAtrakcijuUDan(string danId,[FromBody]DodajAtrakcijuUDanModel model)
        {
            const string query=@"
            MATCH(d:Dan {id: $danId}), (a:Atrakcija {id: $atrakcijaId})
            MERGE (d)-[r:POSECUJE]->(a)
            SET r.planiranoVreme=$planiranoVreme
            RETURN d.Id AS danId a.naziv AS atrakcija, r.planiranoVreme AS vreme";

            await using var session=_driver.AsyncSession();
            var cursor=await session.RunAsync(query, new
            {
                danId,
                atrakcijaId=model.AtrakcijaId,
                planiranoVreme=model.PlaniranoVreme
            });

            var record=await cursor.SingleOrDefaultAsync();
            if(record==null)return NotFound("Dan ili atrakcija nisu pronadjeni.");

            return Ok(new {Poruka="Atrakcija dodata u dan.",Atrakcija=record["atrakcija"].As<string>()});
        }

        [HttpGet("{planId}")]
        public async Task<ActionResult<PlanDetaljiModel>>GetPlan(string planId)
    {

        const string query=@"
            MATCH(p:PlanPuta{id: $planId})
            OPTIONAL MATCH (p)-[:SADRZI_DAN]->(d:Dan)
            OPTIONAL MATCH (d)-[:BORAVI_U]->(g:Grad)
            OPTIONAL MATCH (d)-[pos:POSECUJE]->(a:Atrakcija)
            WITH p,d,g,
                 collect(CASE WHEN a ID NOT NULL THEN {
                     atrakcijaId: a.Id,
                     naziv: a.naziv,
                     cena: a.cenaUlaznice,
                     planiranoVreme: pos.planiranoVreme
                 } END) AS aktivnosti,
                 sum(coalesce(a.cenaUlaznice,0.0)) AS cenaUlaznica
            ORDER BY d.redniBroj ASC
            RETURN p.id AS planId,
                   p.naziv AS nazivPlana,
                   p.ukupanBudzet AS ukupanBudzet,
                   collect(CASE WHEN d IS NOT NULL THEN {
                       danId: d.Id,
                       redniBroj: d.redniBroj,
                       grad: coalesce(g.naziv,''),
                       trosakBoravka: coalesce(g.prosecniDnevniTrosak,0.0),
                       aktivnosti: aktivnosti,
                       ukupnoZaDan: coalesce(g.prosecniDnevniTrosak,0.0) + cenaUlaznica
                    } END) AS dani";
        await using var session=_driver.AsyncSession();
        var cursor=await session.RunAsync(query,new {planId});
        var record=await cursor.SingleOrDefaultAsync();

        if (record==null)return NotFound("Plan puta nije pronadjen.");

        var daniList=new List<DanDetaljiModel>();
        var rawDani=record["dani"].As<List<IDictionary<string,object>>>();

        foreach(var d in rawDani)
        {
            var aktivnosti=new List<AktivnostModel>();
            if(d["aktivnosti"] is List<object> rawAkt)
            {
                foreach(var item in rawAkt.OfType<IDictionary<string,object>>())
                {
                    aktivnosti.Add(new AktivnostModel
                    {
                        AtrakcijaId=item["atrakcijaId"]?.ToString() ?? "",
                        Naziv=item["naziv"]?.ToString()?? "",
                        Cena=Convert.ToDouble(item["cena"]),
                        PlaniranoVreme=item["planiranoVreme"]?.ToString()?? ""
                    });
                }
            }
            daniList.Add(new DanDetaljiModel
            {
                DanId=d["danId"]?.ToString()?? "",
                RedniBroj=Convert.ToInt32(d["redniBroj"]),
                Grad=d["grad"]?.ToString()?? "",
                TrosakBoravka=Convert.ToDouble(d["trosakBoravka"]),
                Aktivnosti=aktivnosti,
                UkupnoZaDan=Convert.ToDouble(d["ukupnoZaDan"])
            });
        }
        double ukupanBudzet=record["ukupanBudzet"].As<double>();
        double ukupnoPotroseno=daniList.Sum(x=>x.UkupnoZaDan);
    
        return Ok(new PlanDetaljiModel
        {
            Id=record["planId"].As<string>(),
            Naziv=record["nazivPlana"].As<string>(),
            UkupanBudzet=ukupanBudzet,
            UkupnoPotroseno=ukupnoPotroseno,
            PreostaliBudzet=ukupanBudzet-ukupnoPotroseno,
            Dani=daniList
        });
    }


    [HttpDelete("dani/{danId}/atrakcije/{atrakcijaId}")]
    public async Task<IActionResult>UkloniAtrakcijuIzDana(string danId,string atrakcijaId)
    {
        const string query=@"
        MATCH(d:Dan {id:$danId})-[r:POSECUJE]->(a:Atrakcija {id: $atrakcijaId})
        DELETE r";
        await using var session=_driver.AsyncSession();
        await session.RunAsync(query,new {danId,atrakcijaId});
        return Ok(new {Poruka="Atrakcija je uklonjena iz plana."});
    }


    [HttpDelete("{planId}")]
    public async Task<IActionResult>ObrisiPlan(string planId)
    {
        const string query=@"
        MATCH(p:PlanPuta{id: $planId})
        OPTIONAL MATCH(p)-[:SADRZI_DAN]->(d:Dan)
        DETACH DELETE d,p";

        await using var session=_driver.AsyncSession();
        await session.RunAsync(query,new {planId});
        return Ok(new{Poruka="Plan puta je uspesno obrisan."});
    }
}