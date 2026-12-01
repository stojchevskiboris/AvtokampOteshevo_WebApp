using System;
using System.ComponentModel.DataAnnotations;

namespace Project_IT.Models
{
    public class Reservation
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "E-mail адреса")]
        [Required(ErrorMessage = "Полето е задолжително")]
        [StringLength(254)]
        [RegularExpression(@"^[\w-\.]+@([\w-]+\.)+[\w-]{2,4}$",
                            ErrorMessage = "Внесете валидна e-mail адреса")]
        public string Email { get; set; }

        [Display(Name = "Име")]
        [StringLength(100)]
        public string FirstName { get; set; }

        [Display(Name = "Презиме")]
        [StringLength(100)]
        public string LastName { get; set; }

        [Display(Name = "Име и презиме")]
        [StringLength(200)]
        public string FullName { get; set; }

        [Display(Name = "Телефон")]
        [StringLength(50)]
        public string Phone { get; set; }

        [Display(Name = "Ноќевања")]
        public int Days { get; set; }

        [Display(Name = "Лица")]
        public int Guests { get; set; }

        [Display(Name = "Дата на пристигнување")]
        public DateTime? CheckInDate { get; set; }

        [Display(Name = "Дата на заминување")]
        public DateTime? CheckOutDate { get; set; }

        [Display(Name = "Цена")]
        public int Price { get; set; }

        [Display(Name = "Тип на сместување")]
        [StringLength(100)]
        public string AccommodationType { get; set; }

        [Display(Name = "Статус")]
        [StringLength(50)]
        public string Status { get; set; } = "New";

        [Display(Name = "Забелешка")]
        [StringLength(2000)]
        [DataType(DataType.MultilineText)]
        public string Info { get; set; }

        [Display(Name = "Платформа")]
        [StringLength(100)]
        public string UserPlatform { get; set; }

        [Display(Name = "Оперативен систем")]
        [StringLength(100)]
        public string UserOs { get; set; }

        [Display(Name = "User Agent")]
        [StringLength(500)]
        public string UserAgent { get; set; }

        [Display(Name = "IP адреса")]
        [StringLength(100)]
        public string IPAddress { get; set; }

        [StringLength(100)]
        public string UserIp { get; set; }

        [StringLength(100)]
        public string UserBrowser { get; set; }

        [StringLength(200)]
        public string UserVersion { get; set; }

        [StringLength(100)]
        public string UserCountry { get; set; }

        [StringLength(500)]
        public string UserReferrer { get; set; }

        [Display(Name = "Креирано")]
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        [Display(Name = "Променето")]
        public DateTime? ModifiedOn { get; set; }
    }
}
