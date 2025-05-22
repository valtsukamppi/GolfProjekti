using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class NaytaMatchPlayTulosViewModel
	{
        public string Pelaaja1Nimi { get; set; }
        public string Pelaaja2Nimi { get; set; }

        public int Pelaaja1Voitot { get; set; }
        public int Pelaaja2Voitot { get; set; }

        public List<MatchPlayReikaTulosNakyma> ReikaTulokset { get; set; }
    }
    public class MatchPlayReikaTulosNakyma
    {
        public int ReikaNumero { get; set; }
        public string VoittajaNimi { get; set; }
    }
}