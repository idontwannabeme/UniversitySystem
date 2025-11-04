using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityInformationSystem.Data;
using UniversityInformationSystem.Models;

namespace UniversityInformationSystem.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class TeachersController : ControllerBase
    {
        private readonly UniversityContext _context;

        public TeachersController(UniversityContext context)
        {
            _context = context;
        }

        // GET: api/teachers
        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetTeachers([FromQuery] string userEmail)
        {
            try
            {
                // Обязательная проверка авторизации
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
                if (user == null)
                {
                    return Unauthorized(new { error = "Пользователь не авторизован" });
                }

                // Все авторизованные пользователи могут видеть список преподавателей
                var teachers = await _context.Teachers
                    .Include(t => t.Faculty)
                    .OrderBy(t => t.LastName)
                    .ThenBy(t => t.FirstName)
                    .Select(t => new
                    {
                        t.Id,
                        t.TeacherId,
                        t.FirstName,
                        t.LastName,
                        t.MiddleName,
                        t.Email,
                        t.Phone,
                        Faculty = new { t.Faculty.Id, t.Faculty.Name },
                        t.FacultyId,
                        t.Position,
                        t.AcademicDegree,
                        t.Status,
                        CreatedAt = t.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ss"),
                        UpdatedAt = t.UpdatedAt.HasValue ? t.UpdatedAt.Value.ToString("yyyy-MM-ddTHH:mm:ss") : null
                    })
                    .ToListAsync();

                return Ok(teachers);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // POST: api/teachers
        [HttpPost]
        public async Task<ActionResult<Teacher>> PostTeacher([FromBody] CreateTeacherRequest request, [FromQuery] string userEmail)
        {
            try
            {
                // Проверка прав - только админ может добавлять преподавателей
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
                if (user == null)
                {
                    return Unauthorized(new { error = "Пользователь не авторизован" });
                }

                if (user.Role != UserRole.Admin)
                {
                    return Forbid("Только администраторы могут добавлять преподавателей");
                }

                // Остальная логика создания преподавателя...
                var teacher = new Teacher
                {
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    MiddleName = request.MiddleName,
                    TeacherId = request.TeacherId,
                    Email = request.Email,
                    Phone = request.Phone,
                    FacultyId = request.FacultyId,
                    Position = request.Position,
                    AcademicDegree = request.AcademicDegree,
                    Status = request.Status,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = null
                };

                _context.Teachers.Add(teacher);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetTeachers), new { id = teacher.Id }, teacher);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // Аналогично для PUT и DELETE - только для админов
    }

    public class CreateTeacherRequest
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
        public string TeacherId { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public int FacultyId { get; set; }
        public string? Position { get; set; }
        public string? AcademicDegree { get; set; }
        public TeacherStatus Status { get; set; } = TeacherStatus.Active;
    }
}