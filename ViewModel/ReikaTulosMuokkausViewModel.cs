using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class ReikaTulosMuokkausViewModel
	{
        public int KierrosID { get; set; }
        public List<ReikaTulosEditViewModel> Reiät { get; set; }
    }
    public class ReikaTulosEditViewModel
    {
        public int ReikaID { get; set; }
        public int ReikaNumero { get; set; }
        public int Par { get; set; }

        [Range(1, 20, ErrorMessage = "Anna lyöntimäärä väliltä 1–20.")]
        public int Lyonnit { get; set; }
    }
}