using AssetFlow.Application.Abstractions;
using AssetFlow.Application.Dtos;
using AssetFlow.Application.Queries;
using MediatR;

namespace AssetFlow.Application.Handlers;

// Thin read-model handlers for the lookup controllers. Each one delegates
// to the repository's GetAllAsync and projects the entity to the wire DTO.
// They are deliberately not async-fan-out (no need to parallelise four
// single-table scans that are sub-millisecond on Cosmos).

public class GetAllVendorsHandler : IRequestHandler<GetAllVendorsQuery, IReadOnlyList<VendorDto>>
{
    private readonly IUnitOfWork _uow;
    public GetAllVendorsHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<VendorDto>> Handle(
        GetAllVendorsQuery request, CancellationToken cancellationToken)
        => (await _uow.Vendors.GetAllAsync(cancellationToken))
            .Select(v => new VendorDto(v.Id, v.Name, v.ContactEmail, v.Phone))
            .ToList();
}

public class GetAllCategoriesHandler : IRequestHandler<GetAllCategoriesQuery, IReadOnlyList<CategoryDto>>
{
    private readonly IUnitOfWork _uow;
    public GetAllCategoriesHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<CategoryDto>> Handle(
        GetAllCategoriesQuery request, CancellationToken cancellationToken)
        => (await _uow.Categories.GetAllAsync(cancellationToken))
            .Select(c => new CategoryDto(c.Id, c.Name, c.Description, c.IsActive))
            .ToList();
}

public class GetAllDepartmentsHandler : IRequestHandler<GetAllDepartmentsQuery, IReadOnlyList<DepartmentDto>>
{
    private readonly IUnitOfWork _uow;
    public GetAllDepartmentsHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<DepartmentDto>> Handle(
        GetAllDepartmentsQuery request, CancellationToken cancellationToken)
        => (await _uow.Departments.GetAllAsync(cancellationToken))
            .Select(d => new DepartmentDto(d.Id, d.Name, d.Code, d.ManagerId, d.IsActive))
            .ToList();
}

public class GetAllEmployeesHandler : IRequestHandler<GetAllEmployeesQuery, IReadOnlyList<EmployeeDto>>
{
    private readonly IUnitOfWork _uow;
    public GetAllEmployeesHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<EmployeeDto>> Handle(
        GetAllEmployeesQuery request, CancellationToken cancellationToken)
        => (await _uow.Employees.GetAllAsync(cancellationToken))
            .Select(e => new EmployeeDto(e.Id, e.FirstName, e.LastName, e.Email, e.DepartmentId, e.ManagerId, e.IsActive))
            .ToList();
}
