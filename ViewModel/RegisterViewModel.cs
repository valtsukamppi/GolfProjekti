using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class RegisterViewModel
	{
        // Pelaaja-tiedot
        [Required]
        public string Etunimi { get; set; }

        [Required]
        public string Sukunimi { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime SyntymaAika { get; set; }

        [Required]
        [EmailAddress]
        public string Sahkoposti { get; set; }

        // Login-tiedot
        [Required]
        public string Kayttajatunnus { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string Salasana { get; set; }
        
    }
}