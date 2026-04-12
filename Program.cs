using E_Voting.Data;
using E_Voting.Data.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add Entity Framework Core with SQL Server
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register repositories
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ICandidateRepository, CandidateRepository>();
builder.Services.AddScoped<IVoteRepository, VoteRepository>();
builder.Services.AddScoped<ICandidateRequestRepository, CandidateRequestRepository>();
builder.Services.AddScoped<IQuestionAnswerRepository, QuestionAnswerRepository>();

var app = builder.Build();

// Seed provinces/districts and ensure an Election row exists
using (var scope = app.Services.CreateScope())
{
    var ctx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    try
    {
        // Apply migrations if any
        ctx.Database.Migrate();
        // Provinces and districts mapping
        if (!ctx.Provinces.Any())
        {
            var provinces = new List<E_Voting.Models.Province>
            {
                new E_Voting.Models.Province { Number = 1, Name = "Koshi Province (P1)" },
                new E_Voting.Models.Province { Number = 2, Name = "Madhesh Province (P2)" },
                new E_Voting.Models.Province { Number = 3, Name = "Bagmati Province (P3)" },
                new E_Voting.Models.Province { Number = 4, Name = "Gandaki Province (P4)" },
                new E_Voting.Models.Province { Number = 5, Name = "Lumbini Province (P5)" },
                new E_Voting.Models.Province { Number = 6, Name = "Karnali Province (P6)" },
                new E_Voting.Models.Province { Number = 7, Name = "Sudurpashchim Province (P7)" }
            };
            ctx.Provinces.AddRange(provinces);
            ctx.SaveChanges();

            // District lists per province (ordered)
            var districtsByProvince = new Dictionary<int, string[]>
            {
                {1, new[]{"Bhojpur","Dhankuta","Ilam","Jhapa","Khotang","Morang","Okhaldhunga","Panchthar","Sankhuwasabha","Solukhumbu","Sunsari","Taplejung","Terhathum","Udayapur"}},
                {2, new[]{"Bara","Dhanusha","Mahottari","Parsa","Rautahat","Saptari","Sarlahi","Siraha"}},
                {3, new[]{"Bhaktapur","Chitwan","Dhading","Dolakha","Kathmandu","Kavrepalanchok","Lalitpur","Makwanpur","Nuwakot","Ramechhap","Rasuwa","Sindhuli","Sindhupalchok"}},
                {4, new[]{"Baglung","Gorkha","Kaski","Lamjung","Manang","Mustang","Myagdi","Nawalpur (East)","Parbat","Syangja","Tanahun"}},
                {5, new[]{"Arghakhanchi","Banke","Bardiya","Dang","Gulmi","Kapilvastu","Parasi (West)","Palpa","Pyuthan","Rolpa","Rukum East","Rupandehi"}},
                {6, new[]{"Dailekh","Dolpa","Humla","Jajarkot","Jumla","Kalikot","Mugu","Rukum West","Salyan","Surkhet"}},
                {7, new[]{"Achham","Baitadi","Bajhang","Bajura","Dadeldhura","Darchula","Doti","Kailali","Kanchanpur"}}
            };

            foreach (var kv in districtsByProvince)
            {
                var prov = ctx.Provinces.First(p => p.Number == kv.Key);
                int dnum = 1;
                foreach (var dname in kv.Value)
                {
                    ctx.Districts.Add(new E_Voting.Models.District { Name = dname, Number = dnum++, ProvinceId = prov.Id });
                }
            }
            ctx.SaveChanges();
        }

        // Ensure an election row exists with proper dates
        var existingElection = ctx.Elections.FirstOrDefault();
        if (existingElection == null)
        {
            ctx.Elections.Add(new E_Voting.Models.Election 
            { 
                CandidateRegistrationStartDate = DateTime.Now.AddDays(-1), // Started yesterday
                CandidateRegistrationEndDate = DateTime.Now.AddDays(7), // Ends in 7 days
                VotingStartDate = DateTime.Now.AddDays(8), // Starts after registration
                VotingEndDate = DateTime.Now.AddDays(15), // Ends 7 days later
                IsOpen = false 
            });
            ctx.SaveChanges();
        }
        else if (!existingElection.CandidateRegistrationStartDate.HasValue || !existingElection.VotingStartDate.HasValue)
        {
            // Update existing election if dates are not set
            existingElection.CandidateRegistrationStartDate = DateTime.Now.AddDays(-1);
            existingElection.CandidateRegistrationEndDate = DateTime.Now.AddDays(7);
            existingElection.VotingStartDate = DateTime.Now.AddDays(8);
            existingElection.VotingEndDate = DateTime.Now.AddDays(15);
            ctx.SaveChanges();
        }
    }
    catch (Exception ex)
    {
        // If migrations cannot be applied in this environment, try EnsureCreated to create schema for development/testing.
        Console.WriteLine("Seeding error (try EnsureCreated fallback): " + ex.Message);
        try
        {
            ctx.Database.EnsureCreated();
        }
        catch (Exception inner)
        {
            Console.WriteLine("EnsureCreated also failed: " + inner.Message);
        }
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
