namespace NewsAgency.Api.Options;

public class LockingOptions
{
    public int DefaultMinutes { get; set; } = 1440; //Ovo je 24 sata maksimalnog moguceg zakjlucavanja
}

