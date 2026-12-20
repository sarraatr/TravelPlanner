using Microsoft.Net.Http.Headers;

namespace TravelPlannerAPI.Models;

public class GradModel
{
    public string Naziv {get;set;}=string.Empty;
    public string Drzava {get;set;}=string.Empty;
    public double ProsecniDnevniTrosak{get;set;}
}
public class KorisnikModel
{
    public string Id {get;set;}=string.Empty;
    public string Ime {get;set;}=string.Empty;
    public double Budzet{get;set;}
    public List<object> Interesovanja{get;set;}=new();
    public List<object> Planovi{get;set;}=new();
}

public class InteresovanjeTezinaModel
{
    public string Naziv{get;set;}=string.Empty;
    public int Tezina{get;set;}
}

public class RutaModel
{
    public List<string> Gradovi { get; set; } = new();
    public List<string> PrevoznaSredstva { get; set; } = new();
    public double UkupnaCena { get; set; }
    public int UkupnoVremeMinuti { get; set; }
    public int BrojPresedanja { get; set; }
}

public class AtrakcijaPreporukaModel
{
    public string Id { get; set; }=string.Empty;
    public string Naziv { get; set;}=string.Empty;
    public string Kategorija{ get; set; }=string.Empty;
    public double CenaUlaznice{ get; set; }
    public double TrajanjeSati{ get; set;}
    public double Ocena {get; set; }
    public double SkorPreporuke{get; set; }


}

public class KreirajPlanModel
{
    public string KorisnikId { get; set; } = string.Empty;
    public string Naziv { get; set; } = string.Empty;
    public double UkupanBudzet { get; set; }
}

public class DodajDanModel
{
    public int RedniBroj{get;set;}
    public string GradNaziv{get;set;}=string.Empty;

}

public class DodajAtrakcijuUDanModel
{
    public string AtrakcijaId { get; set; }=string.Empty;
    public string PlaniranoVreme {get;set;}="10:00";

}

public class AktivnostModel
{
    public string AtrakcijaId {get;set;}=string.Empty;
    public string Naziv {get;set;}=string.Empty;
    public double Cena {get;set;}
    public string PlaniranoVreme {get;set;}=string.Empty;
}

public class DanDetaljiModel
{
        public string DanId {get;set;}=string.Empty;
        public int RedniBroj {get; set;}
        public string Grad {get; set;}=string.Empty;
        public double TrosakBoravka {get;set;}
        public List<AktivnostModel> Aktivnosti {get;set;}=new();
        public double UkupnoZaDan {get;set;}

}

public class PlanDetaljiModel
{
    public string Id {get;set;}=string.Empty;
    public string Naziv {get;set;}=string.Empty;
    public double UkupanBudzet{get;set;}
    public double UkupnoPotroseno{get;set;}
    public double PreostaliBudzet{get;set;}
    public List<DanDetaljiModel>Dani{get;set;}=new();
}

