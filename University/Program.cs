using Microsoft.EntityFrameworkCore;
using University.Models;
using UniversityInformationSystem.Data;
using UniversityInformationSystem.Models;
using UniversityInformationSystem.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add DbContext
builder.Services.AddDbContext<UniversityContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add UserService
builder.Services.AddScoped<IUserService, UserService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Initialize database
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<UniversityContext>();

    try
    {
        Console.WriteLine("🔍 Проверка подключения к базе данных...");

        // Проверяем, существует ли база данных
        bool databaseExists = await context.Database.CanConnectAsync();

        if (!databaseExists)
        {
            Console.WriteLine("📦 База данных не существует. Создаем новую...");

            // Создаем базу данных и применяем миграции
            await context.Database.EnsureCreatedAsync();
            Console.WriteLine("✅ База данных создана успешно!");

            // Здесь можно добавить начальные данные
            await SeedInitialData(context);
        }
        else
        {
            Console.WriteLine("✅ База данных уже существует. Продолжаем работу...");

            // Проверяем, есть ли необходимые таблицы
            try
            {
                // Простая проверка - пытаемся выполнить запрос к таблице Students
                var studentCount = await context.Students.CountAsync();
                Console.WriteLine($"📊 В базе данных найдено {studentCount} студентов");
            }
            catch
            {
                Console.WriteLine("⚠️ Таблицы не соответствуют модели. Применяем миграции...");
                await context.Database.EnsureCreatedAsync();
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Ошибка работы с базой данных: {ex.Message}");

        // Если ошибка связана с подключением, пытаемся создать базу
        if (ex.Message.Contains("Cannot open database") || ex.Message.Contains("Login failed"))
        {
            Console.WriteLine("🔄 Пытаемся создать базу данных...");
            try
            {
                await context.Database.EnsureCreatedAsync();
                Console.WriteLine("✅ База данных создана успешно!");
                await SeedInitialData(context);
            }
            catch (Exception createEx)
            {
                Console.WriteLine($"❌ Не удалось создать базу данных: {createEx.Message}");
            }
        }
    }
}

app.Run();

// Функция для добавления начальных данных
async Task SeedInitialData(UniversityContext context)
{
    try
    {
        Console.WriteLine("🌱 Добавляем начальные данные...");

        // Проверяем, есть ли уже факультеты
        if (!await context.Faculties.AnyAsync())
        {
            var faculties = new[]
            {
                new Faculty {
                    Name = "Информатики и вычислительной техники",
                    Description = "Факультет информационных технологий и программирования",
                    Dean = "Иванов А.С.",
                    Email = "faculty1@university.ru",
                    Phone = "+7 (495) 111-11-11"
                },
                new Faculty {
                    Name = "Экономический",
                    Description = "Экономический факультет",
                    Dean = "Петрова М.В.",
                    Email = "faculty2@university.ru",
                    Phone = "+7 (495) 222-22-22"
                },
                new Faculty {
                    Name = "Юридический",
                    Description = "Юридический факультет",
                    Dean = "Сидоров П.К.",
                    Email = "faculty3@university.ru",
                    Phone = "+7 (495) 333-33-33"
                },
                new Faculty {
                    Name = "Филологический",
                    Description = "Филологический факультет",
                    Dean = "Козлова А.М.",
                    Email = "faculty4@university.ru",
                    Phone = "+7 (495) 444-44-44"
                }
            };

            await context.Faculties.AddRangeAsync(faculties);
            await context.SaveChangesAsync();
            Console.WriteLine($"✅ Добавлено {faculties.Length} факультетов");
        }

        // Проверяем, есть ли уже студенты
        if (!await context.Students.AnyAsync())
        {
            var faculty1 = await context.Faculties.FirstAsync(f => f.Name.Contains("Информатики"));
            var faculty2 = await context.Faculties.FirstAsync(f => f.Name.Contains("Эконом"));

            var students = new[]
            {
                new Student {
                    FirstName = "Алексей",
                    LastName = "Иванов",
                    MiddleName = "Петрович",
                    StudentId = "ST2021001",
                    Email = "ivanov@student.university.ru",
                    FacultyId = faculty1.Id,
                    Course = 3,
                    Group = "ИВТ-31",
                    Phone = "+7 (915) 123-45-67",
                    Status = StudentStatus.Active,
                    EnrollmentDate = DateTime.Now.AddYears(-2)
                },
                new Student {
                    FirstName = "Мария",
                    LastName = "Петрова",
                    MiddleName = "Сергеевна",
                    StudentId = "ST2021002",
                    Email = "petrova@student.university.ru",
                    FacultyId = faculty2.Id,
                    Course = 2,
                    Group = "ЭК-22",
                    Phone = "+7 (915) 123-45-68",
                    Status = StudentStatus.Active,
                    EnrollmentDate = DateTime.Now.AddYears(-1)
                }
            };

            await context.Students.AddRangeAsync(students);
            await context.SaveChangesAsync();
            Console.WriteLine($"✅ Добавлено {students.Length} студентов");
        }

        // Проверяем, есть ли уже преподаватели
        if (!await context.Teachers.AnyAsync())
        {
            var faculty1 = await context.Faculties.FirstAsync(f => f.Name.Contains("Информатики"));

            var teachers = new[]
            {
                new Teacher {
                    FirstName = "Александр",
                    LastName = "Иванов",
                    MiddleName = "Сергеевич",
                    TeacherId = "TCH2021001",
                    Email = "ivanov@university.ru",
                    FacultyId = faculty1.Id,
                    Position = "Профессор",
                    AcademicDegree = "Доктор технических наук",
                    Phone = "+7 (495) 222-22-22",
                    Status = TeacherStatus.Active
                },
                new Teacher {
                    FirstName = "Мария",
                    LastName = "Петрова",
                    MiddleName = "Владимировна",
                    TeacherId = "TCH2021002",
                    Email = "petrova@university.ru",
                    FacultyId = faculty1.Id,
                    Position = "Доцент",
                    AcademicDegree = "Кандидат технических наук",
                    Phone = "+7 (495) 222-22-23",
                    Status = TeacherStatus.Active
                }
            };

            await context.Teachers.AddRangeAsync(teachers);
            await context.SaveChangesAsync();
            Console.WriteLine($"✅ Добавлено {teachers.Length} преподавателей");
        }

        Console.WriteLine("🎉 Начальные данные успешно добавлены!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️ Ошибка при добавлении начальных данных: {ex.Message}");
    }
}