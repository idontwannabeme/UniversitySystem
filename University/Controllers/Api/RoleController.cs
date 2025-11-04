
﻿using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityInformationSystem.Data;
using UniversityInformationSystem.Models;

namespace UniversityInformationSystem.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class RoleController : ControllerBase
    {
        private readonly UniversityContext _context;

        public RoleController(UniversityContext context)
        {
            _context = context;
        }

        // GET: api/role/permissions
        [HttpGet("permissions")]
        public IActionResult GetPermissions([FromQuery] string role = "Student")
        {
            var permissions = GetRolePermissions(role);
            return Ok(permissions);
        }

        // GET: api/role/current-user-permissions
        [HttpGet("current-user-permissions")]
        public async Task<IActionResult> GetCurrentUserPermissions([FromQuery] string email)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
            {
                return NotFound(new { error = "Пользователь не найден" });
            }

            var permissions = GetRolePermissions(user.Role.ToString());
            return Ok(new
            {
                Role = user.Role.ToString(),
                Permissions = permissions
            });
        }

        private object GetRolePermissions(string role)
        {
            return role.ToLower() switch
            {
                "student" => new
                {
                    CanViewNews = true,
                    CanViewHome = true,
                    CanViewMaterials = true,
                    CanViewOwnGrades = true,
                    CanViewSchedule = true,
                    CanManageGrades = false,
                    CanManageStudents = false,
                    CanManageTeachers = false,
                    CanManageAllData = false,
                    MenuItems = new[] { "Главная", "Новости", "Материалы", "Оценки", "Расписание" }
                },
                "teacher" => new
                {
                    CanViewNews = true,
                    CanViewHome = true,
                    CanViewMaterials = true,
                    CanViewOwnGrades = true,
                    CanViewSchedule = true,
                    CanManageGrades = true,
                    CanManageStudents = false,
                    CanManageTeachers = false,
                    CanManageAllData = false,
                    MenuItems = new[] { "Главная", "Новости", "Материалы", "Оценки", "Расписание", "Управление оценками" }
                },
                "admin" => new
                {
                    CanViewNews = true,
                    CanViewHome = true,
                    CanViewMaterials = true,
                    CanViewOwnGrades = true,
                    CanViewSchedule = true,
                    CanManageGrades = true,
                    CanManageStudents = true,
                    CanManageTeachers = true,
                    CanManageAllData = true,
                    MenuItems = new[] { "Главная", "Новости", "Материалы", "Оценки", "Расписание", "Студенты", "Преподаватели", "Администрирование" }
                },
                _ => new
                {
                    CanViewNews = false,
                    CanViewHome = false,
                    CanViewMaterials = false,
                    CanViewOwnGrades = false,
                    CanViewSchedule = false,
                    CanManageGrades = false,
                    CanManageStudents = false,
                    CanManageTeachers = false,
                    CanManageAllData = false,
                    MenuItems = Array.Empty<string>()
                }
            };
        }
    }
}
