using BarberWeb.Application.Common;
using BarberWeb.Application.Common.Interfaces;
using BarberWeb.Application.DTOs.Request;
using BarberWeb.Application.DTOs.Response;
using BarberWeb.Application.Services.Interfaces;
using BarberWeb.Domain.Entities;
using BarberWeb.Domain.Exception;
using BarberWeb.Domain.Interfaces;

namespace BarberWeb.Application.Services;

public class CustomerService : ICustomerService
{
    private const string NotFoundMessage = "Customer not found.";
    private const string ConflictMessage = "Customer already exists.";

    private readonly ICustomerRepository _repository;
    private readonly ISchedulingHoursRepository _schedulingHoursRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CustomerService(
        ICustomerRepository repository,
        ISchedulingHoursRepository schedulingHoursRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _repository = repository;
        _schedulingHoursRepository = schedulingHoursRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<CustomerResponse>> GetByIdAsync(int id)
    {
        var customer = await _repository.GetByIdAsync(id);
        if (customer == null)
            return Result<CustomerResponse>.Failure(ErrorType.NotFound, NotFoundMessage);

        return Result<CustomerResponse>.Success(ToResponse(customer));
    }

    public async Task<Result<CustomerResponse>> GetByEmailAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return Result<CustomerResponse>.Failure(ErrorType.InvalidEntry, "Email is required.");

        var customer = await _repository.GetByEmailAsync(email.Trim());
        if (customer == null)
            return Result<CustomerResponse>.Failure(ErrorType.NotFound, NotFoundMessage);

        return Result<CustomerResponse>.Success(ToResponse(customer));
    }

    public async Task<Result<List<CustomerResponse>>> GetAllAsync()
    {
        var customers = await _repository.GetAllAsync();

        return Result<List<CustomerResponse>>.Success(customers.Select(ToResponse).ToList());
    }

    public async Task<Result<CustomerResponse>> CreateAsync(CustomerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var customer = new Customer(
            request.Name,
            request.Email,
            PhoneNumberNormalizer.Normalize(request.PhoneNumber));

        try
        {
            var created = await _repository.CreateAsync(customer);
            return Result<CustomerResponse>.Success(ToResponse(created));
        }
        catch (UniqueConstraintViolationException)
        {
            return Result<CustomerResponse>.Failure(ErrorType.Conflict, ConflictMessage);
        }
    }

    public async Task<Result<CustomerResponse>> UpdateAsync(int id, CustomerRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var customer = await _repository.GetByIdAsync(id);
        if (customer == null)
            return Result<CustomerResponse>.Failure(ErrorType.NotFound, NotFoundMessage);

        customer.Update(request.Name, request.Email, PhoneNumberNormalizer.Normalize(request.PhoneNumber));

        try
        {
            await _repository.UpdateAsync(customer);
            return Result<CustomerResponse>.Success(ToResponse(customer));
        }
        catch (UniqueConstraintViolationException)
        {
            return Result<CustomerResponse>.Failure(ErrorType.Conflict, ConflictMessage);
        }
    }

    public async Task<Result> DeleteAsync(int id, bool confirmCancellation = false)
    {
        var customer = await _repository.GetByIdAsync(id);
        if (customer == null)
            return Result.Failure(ErrorType.NotFound, NotFoundMessage);

        var now = _dateTimeProvider.GetCurrentInstant();
        var futureAppointments = await _schedulingHoursRepository.GetFutureActiveByCustomerAsync(id, now);

        if (futureAppointments.Count > 0 && !confirmCancellation)
        {
            return Result.Failure(
                ErrorType.BusinessRule,
                $"Customer has {futureAppointments.Count} future appointment(s) that will be canceled " +
                "if the customer is deactivated. Repeat the request with confirm=true to proceed.");
        }

        foreach (var appointment in futureAppointments)
            appointment.Cancel(now, CancellationReason.CustomerDeactivated);

        customer.Deactivate(now);

        await _repository.DeactivateAsync(customer, futureAppointments);
        return Result.Success();
    }

    private static CustomerResponse ToResponse(Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);
        return new CustomerResponse
        {
            Id = customer.Id,
            Name = customer.Name,
            Email = customer.Email
        };
    }
}
