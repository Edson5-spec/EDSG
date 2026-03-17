using EDSG.Controllers;

public class SystemStatsViewModel {
    // User Statistics
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int PremiumUsers { get; set; }
    public int Professionals { get; set; }

    // Service Statistics
    public int TotalServices { get; set; }
    public int ServicesThisMonth { get; set; }
    public double AverageServicePrice { get; set; }

    // Financial Statistics
    public decimal TotalRevenue { get; set; }
    public decimal RevenueThisMonth { get; set; }

    // Rating Statistics
    public double AverageRating { get; set; }
    public int TotalRatings { get; set; }

    // Recent Growth
    public int NewUsersThisMonth { get; set; }

    // Category Distribution
    public List<CategoryStat> CategoryStats { get; set; }

    // Serviços Profissionais Stats
    public int TotalServicosProfissionais { get; set; }
    public int ServicosProfissionaisAtivos { get; set; }
    public List<CategoryStat> ServicosProfissionaisPorCategoria { get; set; }

    // Portfolio Items Stats
    public int TotalPortfolioItems { get; set; }
    public int ActivePortfolioItems { get; set; }
}