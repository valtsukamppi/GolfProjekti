using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class PistebogeySyottoViewModel
	{
        public int KilpailuID { get; set; }
        public int PelaajaID { get; set; }
        public string PelaajaNimi { get; set; }
        public List<PistebogeyReikaTulosRivi> ReikaTulokset { get; set; }
    }
    public class PistebogeyReikaTulosRivi
    {
        public int ReikaID { get; set; }
        public int ReikaNumero { get; set; }
        public int Par { get; set; }
        public int Pisteet { get; set; }
    }
}