namespace SIMS.SimsDB.Entities
{
    /// <summary>A major / academic program that students and courses can belong to.</summary>
    public class AcademicProgram
    {
        public string Name { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }
}
