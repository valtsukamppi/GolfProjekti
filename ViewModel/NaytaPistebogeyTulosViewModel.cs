using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class NaytaPistebogeyTulosViewModel
	{
        public int KilpailuID { get; set; }
        public string PelaajaNimi { get; set; }
        public int PelaajaID { get; set; }
        public string GolfkenttaNimi { get; set; }
        public int PisteetYhteensa { get; set; }
        public List<ReikaPisteViewModel> Reiakohtaiset { get; set; }
    }
    public class ReikaPisteViewModel
    {
        public int ReikaNumero { get; set; }
        public int Par { get; set; }
        public int Pisteet { get; set; }
    }
}