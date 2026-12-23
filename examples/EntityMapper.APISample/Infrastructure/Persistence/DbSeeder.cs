using EntityMapper.APISample.Domain.Entities;

namespace EntityMapper.APISample.Infrastructure.Persistence
{
    public static class DbSeeder
    {
        public static ApplicationDBContext Seed(this ApplicationDBContext context)
        {
            if (!context.Users.Any())
            {
                context.Users.Add(new User()
                {
                    UserName = "ada",
                    Email = "ada@example.com",
                    RefreshTokens = [
                        new RefreshToken()
                        {
                            ExpiresOn = new DateTimeOffset(2027, 12, 31, 0, 0, 0, TimeSpan.Zero)
                        }
                    ]
                });

                context.SaveChanges();
            }

            return context;
        }
    }
}
