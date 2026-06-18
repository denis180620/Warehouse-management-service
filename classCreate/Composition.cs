namespace ResultsApiCalculation.ClassCraete
{
    public class Composition
    {
        public int Id { get; set; }
        public double Cell { get; set; }
        public string NameTourniquest { get; set; }

        public Composition() { }
        public Composition(double cell) => Cell = cell;
        public Composition(double cell,string nameTourniquest)
        {
            NameTourniquest = nameTourniquest;
            Cell = cell;
        }
    }
    public class HistoryOperation
    {
        public int Id { get; set; }
        public string TourniquestName { get; set; } = string.Empty;
        public string OperationType { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string? OldVersion { get; set; }
        public string? NewVersion { get; set; }
        public DateTime OccurredAt { get; set; }
        public string? UserName { get; set; }
        public double CompositionCell {get; set;}

        // Внешний ключ
        public int? TourniquestId { get; set; }
        public ResultsApiCalculation.ClassCraete.Tourniquest? Tourniquest { get; set; }
    }
}
