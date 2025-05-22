using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class OmaKilpailuViewModel
	{
        public int KilpailuID { get; set; }
        public string KilpailuNimi { get; set; }
        public string Pelimuoto { get; set; }
        public string Kentta { get; set; }
        public DateTime Alkupaiva { get; set; }
        public string Tyyppi { get; set; } // Yksilö, Joukkue, Matchplay
        public List<string> JoukkueenPelaajat { get; set; }
        public string Vastustaja { get; set; }
    }
}