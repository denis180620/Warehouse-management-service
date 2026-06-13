using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ResultsApiCalculation.ClassCraete
{

    [Table("Tourniquests")]
    public class Tourniquest
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        // Эти поля соответствуют запросу из лога
        [Column("QuantityCar")]
        public int QuantityCar { get; set; }

        [Column("QuantityProduct")]
        public int QuantityProduct { get; set; }

        [Column("QuantityRemainder")]
        public int QuantityRemainder { get; set; }

        [Column("QuantityWires")]
        public int QuantityWires { get; set; }

        public DateTime DateTime { get; set; }
        public DateTime CreateAt { get; set; }
        public DateTime LastModified { get; set; }

        [Column("CompositionId")]
        public int? CompositionId { get; set; }

        [ForeignKey("CompositionId")]
        public Composition Composition { get; set; }
        public Guid Version { get; set; }
    }
}


