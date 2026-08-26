using AssetFlow.Application.Dtos;
using MediatR;

namespace AssetFlow.Application.Queries;

// Read-only lookup queries for P0.5. Each returns a flat list of DTOs;
// there's no paging because the reference data sets are small (vendors,
// categories, departments) and a frontend select control doesn't need it.

public record GetAllVendorsQuery() : IRequest<IReadOnlyList<VendorDto>>;

public record GetAllCategoriesQuery() : IRequest<IReadOnlyList<CategoryDto>>;

public record GetAllDepartmentsQuery() : IRequest<IReadOnlyList<DepartmentDto>>;

public record GetAllEmployeesQuery() : IRequest<IReadOnlyList<EmployeeDto>>;
