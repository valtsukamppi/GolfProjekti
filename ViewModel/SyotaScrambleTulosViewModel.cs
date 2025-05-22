using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class SyotaScrambleTulosViewModel
	{
        public int KilpailuID { get; set; }
        public List<NormaaliScrambleViewModel> Reikatulokset { get; set; }
    }
    public class NormaaliScrambleViewModel
    {
        public int ReikaID { get; set; }
        public int ReikaNumero { get; set; }
        public int Par { get; set; }
        public int Lyonnit { get; set; }
    }
}