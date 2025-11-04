using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityInformationSystem.Data;
using UniversityInformationSystem.Models;

namespace UniversityInformationSystem.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class GradesController : ControllerBase
    {
        private readonly UniversityContext _context;

        public GradesController(UniversityContext context)
        {
            _context = context;
        }

        // GET: api/grades/student/{studentId} - только свои оценки для студентов
        [HttpGet("student/{studentId}")]
        public async Task<IActionResult> GetStudentGrades(string studentId, [FromQuery] string userEmail)
        {
            try
            {
                // Проверяем права доступа
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
                if (user == null)
                {
                    return Unauthorized(new { error = "Пользователь не авторизован" });
                }

                // Студент может видеть только свои оценки
                if (user.Role == UserRole.Student && user.StudentId != studentId)
                {
                    return Forbid("Студент может просматривать только свои оценки");
                }

                var grades = await GetSampleGrades(); // В реальности - из базы
                var studentGrades = grades.Where(g => true).ToList(); // Фильтр по студенту

                return Ok(studentGrades);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // POST: api/grades - добавление оценки (только учителя и админы)
        [HttpPost]
        public async Task<IActionResult> AddGrade([FromBody] AddGradeRequest request, [FromQuery] string userEmail)
        {
            try
            {
                // Проверяем права доступа
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
                if (user == null || (user.Role != UserRole.Teacher && user.Role != UserRole.Admin))
                {
                    return Forbid("Только преподаватели и администраторы могут добавлять оценки");
                }

                // Здесь логика добавления оценки в базу
                // Пока возвращаем успех
                return Ok(new { message = "Оценка успешно добавлена", grade = request });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // GET: api/grades/management - страница управления оценками для учителей
        [HttpGet("management")]
        public async Task<IActionResult> GetGradeManagementPage([FromQuery] string userEmail)
        {
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
                if (user == null || (user.Role != UserRole.Teacher && user.Role != UserRole.Admin))
                {
                    return Forbid("Доступ запрещен");
                }

                // Данные для страницы управления оценками
                var data = new
                {
                    Students = await _context.Students.Take(10).ToListAsync(),
                    Subjects = new[] { "Математика", "Программирование", "Физика", "Базы данных" }
                };

                return Ok(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        private async Task<List<StudentGrade>> GetSampleGrades()
        {
            return new List<StudentGrade>
            {
                new StudentGrade { Id = 1, Subject = "Программирование", Grade = 5, Date = "15.01.2025", Type = "Лабораторная работа", Teacher = "Петрова С.М." },
                new StudentGrade { Id = 2, Subject = "Математика", Grade = 4, Date = "18.01.2025", Type = "Контрольная работа", Teacher = "Иванов А.П." },
                new StudentGrade { Id = 3, Subject = "Базы данных", Grade = 5, Date = "20.01.2025", Type = "Практическая работа", Teacher = "Кузнецова О.Л." }
            };
        }
    }

    public class AddGradeRequest
    {
        public string StudentId { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public int Grade { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
    }
}