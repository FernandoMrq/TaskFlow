using Microsoft.Extensions.DependencyInjection;
using TaskManager.Application.Auth.Login;
using TaskManager.Application.Auth.Register;
using TaskManager.Application.Tasks.ChangeStatus;
using TaskManager.Application.Tasks.Create;
using TaskManager.Application.Tasks.Delete;
using TaskManager.Application.Tasks.GetById;
using TaskManager.Application.Tasks.List;
using TaskManager.Application.Tasks.Update;

namespace TaskManager.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddTaskFlowApplication(this IServiceCollection services)
    {
        services.AddScoped<RegisterHandler>();
        services.AddScoped<LoginHandler>();
        services.AddScoped<CreateTaskHandler>();
        services.AddScoped<GetTaskHandler>();
        services.AddScoped<ListTasksHandler>();
        services.AddScoped<UpdateTaskHandler>();
        services.AddScoped<DeleteTaskHandler>();
        services.AddScoped<ChangeTaskStatusHandler>();
        return services;
    }
}
