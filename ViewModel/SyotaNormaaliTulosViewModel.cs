using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class SyotaNormaaliTulosViewModel
	{
        public int KilpailuID { get; set; }
        public List<NormaaliTulosViewModel> Reikatulokset { get; set; }
    }
    public class NormaaliTulosViewModel
    {
        public int ReikaID { get; set; }
        public int ReikaNumero { get; set; }
        public int Par { get; set; }
        public int Lyonnit { get; set; }
    }
}