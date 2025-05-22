using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class MatchPlayReikaTulosViewModel
	{
        public int KilpailuID { get; set; }
        public int Pelaaja1ID { get; set; }
        public int Pelaaja2ID { get; set; }
        public string Pelaaja1Nimi { get; set; }
        public string Pelaaja2Nimi { get; set; }

        public List<ReikaTulosRivi> ReikaTulokset { get; set; }
    }
    public class ReikaTulosRivi
    {
        public int ReikaID { get; set; }
        public int ReikaNumero { get; set; }
        public int? VoittajaPelaajaID { get; set; } // null jos tasapeli
    }
}