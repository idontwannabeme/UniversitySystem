
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityInformationSystem.Data;
using UniversityInformationSystem.Models;

namespace UniversityInformationSystem.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class StudentsController : ControllerBase
    {
        private readonly UniversityContext _context;

        public StudentsController(UniversityContext context)
        {
            _context = context;
        }

        // GET: api/students
        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetStudents([FromQuery] string userEmail)
        {
            try
            {
                // Обязательная проверка авторизации
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
                if (user == null)
                {
                    return Unauthorized(new { error = "Пользователь не авторизован" });
                }

                // Все авторизованные пользователи могут видеть список студентов
                var students = await _context.Students
                    .Include(s => s.Faculty)
                    .OrderBy(s => s.LastName)
                    .ThenBy(s => s.FirstName)
                    .Select(s => new
                    {
                        s.Id,
                        s.StudentId,
                        s.FirstName,
                        s.LastName,
                        s.MiddleName,
                        s.Email,
                        s.Phone,
                        Faculty = new { s.Faculty.Id, s.Faculty.Name },
                        s.FacultyId,
                        s.Course,
                        s.Group,
                        s.Status,
                        EnrollmentDate = s.EnrollmentDate.ToString("yyyy-MM-dd"),
                        CreatedAt = s.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ss"),
                        UpdatedAt = s.UpdatedAt.HasValue ? s.UpdatedAt.Value.ToString("yyyy-MM-ddTHH:mm:ss") : null
                    })
                    .ToListAsync();

                return Ok(students);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // GET: api/students/5
        [HttpGet("{id}")]
        public async Task<ActionResult<object>> GetStudent(int id, [FromQuery] string userEmail)
        {
            try
            {
                // Обязательная проверка авторизации
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
                if (user == null)
                {
                    return Unauthorized(new { error = "Пользователь не авторизован" });
                }

                var student = await _context.Students
                    .Include(s => s.Faculty)
                    .Where(s => s.Id == id)
                    .Select(s => new
                    {
                        s.Id,
                        s.StudentId,
                        s.FirstName,
                        s.LastName,
                        s.MiddleName,
                        s.Email,
                        s.Phone,
                        Faculty = new { s.Faculty.Id, s.Faculty.Name },
                        s.FacultyId,
                        s.Course,
                        s.Group,
                        s.Status,
                        EnrollmentDate = s.EnrollmentDate.ToString("yyyy-MM-dd"),
                        CreatedAt = s.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ss"),
                        UpdatedAt = s.UpdatedAt.HasValue ? s.UpdatedAt.Value.ToString("yyyy-MM-ddTHH:mm:ss") : null
                    })
                    .FirstOrDefaultAsync();

                if (student == null)
                {
                    return NotFound(new { error = "Студент не найден" });
                }

                return Ok(student);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        // POST: api/students
        [HttpPost]
        public async Task<ActionResult<Student>> PostStudent([FromBody] CreateStudentRequest request, [FromQuery] string userEmail)
        {
            try
            {
                // Проверка прав - только админ может добавлять студентов
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
                if (user == null)
                {
                    return Unauthorized(new { error = "Пользователь не авторизован" });
                }

                if (user.Role != UserRole.Admin)
                {
                    return Forbid("Только администраторы могут добавлять студентов");
                }

                // Проверяем, что студент с таким studentId не существует
                var existingStudent = await _context.Students
                    .FirstOrDefaultAsync(s => s.StudentId == request.StudentId);

                if (existingStudent != null)
                {
                    return BadRequest(new { error = "Студент с таким номером студенческого билета уже существует" });
                }

                // Проверяем, что факультет существует
                var facultyExists = await _context.Faculties.AnyAsync(f => f.Id == request.FacultyId);
                if (!facultyExists)
                {
                    return BadRequest(new { error = "Указанный факультет не существует" });
                }

                var student = new Student
                {
                    FirstName = request.FirstName,
                    LastName = request.LastName,
                    MiddleName = request.MiddleName,
                    StudentId = request.StudentId,
                    Email = request.Email,
                    Phone = request.Phone,
                    FacultyId = request.FacultyId,
                    Course = request.Course,
                    Group = request.Group,
                    Status = request.Status,
                    EnrollmentDate = request.EnrollmentDate,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = null
                };

                _context.Students.Add(student);
                await _context.SaveChangesAsync();

                // Загружаем связанные данные для ответа
                await _context.Entry(student)
                    .Reference(s => s.Faculty)
                    .LoadAsync();

                return CreatedAtAction("GetStudent", new { id = student.Id }, new
                {
                    student.Id,
                    student.StudentId,
                    student.FirstName,
                    student.LastName,
                    student.MiddleName,
                    student.Email,
                    student.Phone,
                    Faculty = new { student.Faculty.Id, student.Faculty.Name },
                    student.FacultyId,
                    student.Course,
                    student.Group,
                    student.Status,
                    EnrollmentDate = student.EnrollmentDate.ToString("yyyy-MM-dd"),
                    CreatedAt = student.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ss")
                });
            }
            catch (DbUpdateException ex)
            {
                return StatusCode(500, new { error = $"Ошибка базы данных: {ex.Message}" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Ошибка при создании студента: {ex.Message}" });
            }
        }

        // PUT: api/students/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutStudent(int id, [FromBody] UpdateStudentRequest request, [FromQuery] string userEmail)
        {
            try
            {
                // Проверка прав - только админ может редактировать студентов
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
                if (user == null)
                {
                    return Unauthorized(new { error = "Пользователь не авторизован" });
                }

                if (user.Role != UserRole.Admin)
                {
                    return Forbid("Только администраторы могут редактировать студентов");
                }

                var existingStudent = await _context.Students.FindAsync(id);
                if (existingStudent == null)
                {
                    return NotFound(new { error = "Студент не найден" });
                }

                // Проверяем, что studentId уникален (если изменился)
                if (existingStudent.StudentId != request.StudentId)
                {
                    var studentIdExists = await _context.Students
                        .AnyAsync(s => s.StudentId == request.StudentId && s.Id != id);

                    if (studentIdExists)
                    {
                        return BadRequest(new { error = "Студент с таким номером студенческого билета уже существует" });
                    }
                }

                // Проверяем факультет
                var facultyExists = await _context.Faculties.AnyAsync(f => f.Id == request.FacultyId);
                if (!facultyExists)
                {
                    return BadRequest(new { error = "Указанный факультет не существует" });
                }

                // Обновляем поля
                existingStudent.FirstName = request.FirstName;
                existingStudent.LastName = request.LastName;
                existingStudent.MiddleName = request.MiddleName;
                existingStudent.StudentId = request.StudentId;
                existingStudent.Email = request.Email;
                existingStudent.Phone = request.Phone;
                existingStudent.FacultyId = request.FacultyId;
                existingStudent.Course = request.Course;
                existingStudent.Group = request.Group;
                existingStudent.Status = request.Status;
                existingStudent.EnrollmentDate = request.EnrollmentDate;
                existingStudent.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return NoContent();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!StudentExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            catch (DbUpdateException ex)
            {
                return StatusCode(500, new { error = $"Ошибка базы данных: {ex.Message}" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Ошибка при обновлении студента: {ex.Message}" });
            }
        }

        // DELETE: api/students/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteStudent(int id, [FromQuery] string userEmail)
        {
            try
            {
                // Проверка прав - только админ может удалять студентов
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
                if (user == null)
                {
                    return Unauthorized(new { error = "Пользователь не авторизован" });
                }

                if (user.Role != UserRole.Admin)
                {
                    return Forbid("Только администраторы могут удалять студентов");
                }

                var student = await _context.Students.FindAsync(id);
                if (student == null)
                {
                    return NotFound(new { error = "Студент не найден" });
                }

                _context.Students.Remove(student);
                await _context.SaveChangesAsync();

                return NoContent();
            }
            catch (DbUpdateException ex)
            {
                return StatusCode(500, new { error = $"Ошибка базы данных при удалении: {ex.Message}" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = $"Ошибка при удалении студента: {ex.Message}" });
            }
        }

        // GET: api/students/search?query=Иванов
        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<object>>> SearchStudents(
            [FromQuery] string query = "",
            [FromQuery] int? facultyId = null,
            [FromQuery] int? course = null,
            [FromQuery] string group = "",
            [FromQuery] StudentStatus? status = null,
            [FromQuery] string userEmail = "")
        {
            try
            {
                // Обязательная проверка авторизации
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
                if (user == null)
                {
                    return Unauthorized(new { error = "Пользователь не авторизован" });
                }

                var studentsQuery = _context.Students
                    .Include(s => s.Faculty)
                    .AsQueryable();

                // Применяем фильтры
                if (!string.IsNullOrEmpty(query))
                {
                    studentsQuery = studentsQuery.Where(s =>
                        s.FirstName.Contains(query) ||
                        s.LastName.Contains(query) ||
                        s.MiddleName.Contains(query) ||
                        s.StudentId.Contains(query) ||
                        s.Email.Contains(query));
                }

                if (facultyId.HasValue)
                {
                    studentsQuery = studentsQuery.Where(s => s.FacultyId == facultyId.Value);
                }

                if (course.HasValue)
                {
                    studentsQuery = studentsQuery.Where(s => s.Course == course.Value);
                }

                if (!string.IsNullOrEmpty(group))
                {
                    studentsQuery = studentsQuery.Where(s => s.Group.Contains(group));
                }

                if (status.HasValue)
                {
                    studentsQuery = studentsQuery.Where(s => s.Status == status.Value);
                }

                var students = await studentsQuery
                    .OrderBy(s => s.LastName)
                    .ThenBy(s => s.FirstName)
                    .Select(s => new
                    {
                        s.Id,
                        s.StudentId,
                        s.FirstName,
                        s.LastName,
                        s.MiddleName,
                        s.Email,
                        s.Phone,
                        Faculty = new { s.Faculty.Id, s.Faculty.Name },
                        s.FacultyId,
                        s.Course,
                        s.Group,
                        s.Status,
                        EnrollmentDate = s.EnrollmentDate.ToString("yyyy-MM-dd"),
                        CreatedAt = s.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ss")
                    })
                    .ToListAsync();

                return Ok(students);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        private bool StudentExists(int id)
        {
            return _context.Students.Any(e => e.Id == id);
        }
    }

    public class CreateStudentRequest
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
        public string StudentId { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public int FacultyId { get; set; }
        public int Course { get; set; }
        public string Group { get; set; } = string.Empty;
        public StudentStatus Status { get; set; } = StudentStatus.Active;
        public DateTime EnrollmentDate { get; set; } = DateTime.Now;
    }

    public class UpdateStudentRequest
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
        public string StudentId { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public int FacultyId { get; set; }
        public int Course { get; set; }
        public string Group { get; set; } = string.Empty;
        public StudentStatus Status { get; set; }
        public DateTime EnrollmentDate { get; set; }
    }
}
