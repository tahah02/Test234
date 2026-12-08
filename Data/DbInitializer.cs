namespace ChannelApp.Data;

public static class DbInitializer
{
    public static void Initialize(AppDbContext context)
    {
        // Seed data isolation: non-overlapping records
        if (context.Students.Any())
        {
            return;
        }

        var seedStudents = new[]
        {
            new Models.Student { Name = "Seed Student Alpha", Email = "seed.alpha@example.com", EnrollmentDate = DateTime.UtcNow },
            new Models.Student { Name = "Seed Student Beta", Email = "seed.beta@example.com", EnrollmentDate = DateTime.UtcNow }
        };

        context.Students.AddRange(seedStudents);
        context.SaveChanges();
    }
}