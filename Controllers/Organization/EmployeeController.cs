using EoaBackend.Auth;
using EoaBackend.Data;
using EoaBackend.DTOs.Organization.Employee;
using EoaBackend.Models.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EoaBackend.Controllers.Organization;

[Authorize]
[ApiController]
[Route("api/employees")]
public class EmployeeController(ApplicationDbContext dbContext) : ControllerBase
{
    [Authorize(Policy = PermissionNames.EmployeesRead)]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EmployeeResponse>>> GetEmployees()
    {
        var employees = await dbContext
            .Employees.AsNoTracking()
            .Select(employee => new EmployeeResponse
            {
                Id = employee.Id,
                EmployeeCode = employee.EmployeeCode,
                UserId = employee.UserId,
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                Phone = employee.Phone,
                HireDate = employee.HireDate,
                DepartmentId = employee.DepartmentId,
                DepartmentName = employee.Department.Name,
                DesignationId = employee.DesignationId,
                DesignationName = employee.Designation.Name,
                EmploymentTypeId = employee.EmploymentTypeId,
                EmploymentTypeName = employee.EmploymentType.Name,
            })
            .ToListAsync();

        return Ok(employees);
    }

    [Authorize(Policy = PermissionNames.EmployeesRead)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EmployeeResponse>> GetEmployee(Guid id)
    {
        var employee = await dbContext
            .Employees.AsNoTracking()
            .Where(employee => employee.Id == id)
            .Select(employee => new EmployeeResponse
            {
                Id = employee.Id,
                EmployeeCode = employee.EmployeeCode,
                UserId = employee.UserId,
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                Phone = employee.Phone,
                HireDate = employee.HireDate,
                DepartmentId = employee.DepartmentId,
                DepartmentName = employee.Department.Name,
                DesignationId = employee.DesignationId,
                DesignationName = employee.Designation.Name,
                EmploymentTypeId = employee.EmploymentTypeId,
                EmploymentTypeName = employee.EmploymentType.Name,
            })
            .SingleOrDefaultAsync();

        if (employee is null)
        {
            return NotFound("Employee not found.");
        }

        return Ok(employee);
    }

    [Authorize(Policy = PermissionNames.EmployeesCreate)]
    [HttpPost]
    public async Task<ActionResult<EmployeeResponse>> CreateEmployee(CreateEmployeeRequest request)
    {
        var referencesExist =
            await dbContext.Departments.AnyAsync(x => x.Id == request.DepartmentId)
            && await dbContext.Designations.AnyAsync(x => x.Id == request.DesignationId)
            && await dbContext.EmploymentTypes.AnyAsync(x => x.Id == request.EmploymentTypeId);

        if (!referencesExist)
        {
            return BadRequest("Department, designation, or employment type was not found.");
        }

        var employee = new Employee
        {
            Id = Guid.NewGuid(),
            EmployeeCode = await GenerateEmployeeCodeAsync(),
            FirstName = request.FirstName,
            LastName = request.LastName,
            Phone = request.Phone,
            HireDate = request.HireDate,
            DepartmentId = request.DepartmentId,
            DesignationId = request.DesignationId,
            EmploymentTypeId = request.EmploymentTypeId,
        };

        dbContext.Employees.Add(employee);
        await dbContext.SaveChangesAsync();

        var response = await dbContext
            .Employees.AsNoTracking()
            .Where(employeeEntity => employeeEntity.Id == employee.Id)
            .Select(employeeEntity => new EmployeeResponse
            {
                Id = employeeEntity.Id,
                EmployeeCode = employeeEntity.EmployeeCode,
                UserId = employeeEntity.UserId,
                FirstName = employeeEntity.FirstName,
                LastName = employeeEntity.LastName,
                Phone = employeeEntity.Phone,
                HireDate = employeeEntity.HireDate,
                DepartmentId = employeeEntity.DepartmentId,
                DepartmentName = employeeEntity.Department.Name,
                DesignationId = employeeEntity.DesignationId,
                DesignationName = employeeEntity.Designation.Name,
                EmploymentTypeId = employeeEntity.EmploymentTypeId,
                EmploymentTypeName = employeeEntity.EmploymentType.Name,
            })
            .SingleAsync();

        return CreatedAtAction(nameof(GetEmployee), new { id = employee.Id }, response);
    }

    [Authorize(Policy = PermissionNames.EmployeesUpdate)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateEmployee(Guid id, UpdateEmployeeRequest request)
    {
        var employee = await dbContext.Employees.SingleOrDefaultAsync(employee =>
            employee.Id == id
        );

        if (employee is null)
        {
            return NotFound("Employee not found.");
        }

        employee.FirstName = request.FirstName;
        employee.LastName = request.LastName;
        employee.Phone = request.Phone;
        employee.HireDate = request.HireDate;
        employee.DepartmentId = request.DepartmentId;
        employee.DesignationId = request.DesignationId;
        employee.EmploymentTypeId = request.EmploymentTypeId;

        await dbContext.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Policy = PermissionNames.EmployeesDelete)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteEmployee(Guid id)
    {
        var employee = await dbContext.Employees.SingleOrDefaultAsync(employee =>
            employee.Id == id
        );

        if (employee is null)
        {
            return NotFound("Employee not found.");
        }

        dbContext.Employees.Remove(employee);
        await dbContext.SaveChangesAsync();

        return NoContent();
    }

    private async Task<string> GenerateEmployeeCodeAsync()
    {
        var codes = await dbContext
            .Employees.Where(employee => employee.EmployeeCode != null)
            .Select(employee => employee.EmployeeCode!)
            .ToListAsync();

        var max = 0;
        foreach (var code in codes)
        {
            if (
                code.StartsWith("EMP", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(code.AsSpan(3), out var number)
            )
            {
                max = Math.Max(max, number);
            }
        }

        return $"EMP{max + 1:D3}";
    }
}
