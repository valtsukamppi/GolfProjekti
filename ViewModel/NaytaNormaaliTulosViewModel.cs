using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class NaytaNormaaliTulosViewModel
	{
        public string PelaajaNimi { get; set; }
        public List<NormaaliViewModel> Reikatulokset { get; set; }
        public int Yhteislyonnit { get; set; }
    }
    public class NormaaliViewModel
    {
        public int ReikaNumero { get; set; }
        public int Lyonnit { get; set; }
        public int Par { get; set; }
    }
}