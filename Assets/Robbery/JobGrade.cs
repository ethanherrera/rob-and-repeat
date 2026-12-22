namespace RobAndRepeat
{
    public enum JobOutcome { Escaped, Died, Busted, Abandoned }

    public readonly struct JobGrade
    {
        public readonly string Letter;
        public readonly int Percent;
        public bool Passed => Letter != "F";

        public JobGrade(int haul, int available, JobOutcome outcome = JobOutcome.Escaped)
        {
            // Grade the exact ratio. Rounding is only for the printed receipt.
            long scaled = 100L * System.Math.Clamp(haul, 0, System.Math.Max(0, available));
            Percent = available > 0 ? (int)((scaled + available / 2L) / available) : 0;
            Letter = outcome != JobOutcome.Escaped || haul <= 0 ? "F" :
                available <= 0 ? "D" :
                scaled >= 100L * available ? "S" :
                scaled >= 90L * available ? "A" :
                scaled >= 80L * available ? "B" :
                scaled >= 70L * available ? "C" : "D";
        }
    }
}
