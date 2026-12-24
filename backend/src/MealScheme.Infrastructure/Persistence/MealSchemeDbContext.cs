using Microsoft.EntityFrameworkCore;

namespace MealScheme.Infrastructure.Persistence;

public sealed class MealSchemeDbContext(DbContextOptions<MealSchemeDbContext> options) : DbContext(options);
