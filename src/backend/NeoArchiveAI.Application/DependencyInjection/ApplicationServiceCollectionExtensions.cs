using Microsoft.Extensions.DependencyInjection;

using NeoArchiveAI.Application.AI.Commands.AnalyzeDocument;

using NeoArchiveAI.Application.Authentication.Commands.Login;

using NeoArchiveAI.Application.Categories.Commands.CreateCategory;
using NeoArchiveAI.Application.Categories.Commands.DeleteCategory;
using NeoArchiveAI.Application.Categories.Commands.UpdateCategory;
using NeoArchiveAI.Application.Categories.Queries.GetCategories;
using NeoArchiveAI.Application.Categories.Queries.GetCategoryById;

using NeoArchiveAI.Application.Documents.Commands.CreateDocument;
using NeoArchiveAI.Application.Documents.Commands.DeleteDocument;
using NeoArchiveAI.Application.Documents.Commands.UpdateDocument;
using NeoArchiveAI.Application.Documents.Queries.DownloadDocument;
using NeoArchiveAI.Application.Documents.Queries.GetDocumentById;
using NeoArchiveAI.Application.Documents.Queries.GetDocuments;

using NeoArchiveAI.Application.OCR.Commands.ExtractText;

using NeoArchiveAI.Application.Users.Commands.CreateUser;
using NeoArchiveAI.Application.Users.Commands.BootstrapAdmin;
using NeoArchiveAI.Application.Users.Commands.DeleteUser;
using NeoArchiveAI.Application.Users.Commands.UpdateUser;
using NeoArchiveAI.Application.Users.Commands.PromoteUserToAdmin;
using NeoArchiveAI.Application.Users.Queries.GetUserById;
using NeoArchiveAI.Application.Users.Queries.GetUsers;

namespace NeoArchiveAI.Application.DependencyInjection;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services,
        long maxDocumentFileSizeBytes = DocumentUploadOptions.DefaultMaxFileSizeBytes)
    {
        services.AddSingleton(new DocumentUploadOptions(maxDocumentFileSizeBytes));
        // ============================
        // Categories
        // ============================

        services.AddScoped<CreateCategoryValidator>();
        services.AddScoped<UpdateCategoryValidator>();
        services.AddScoped<DeleteCategoryValidator>();
        services.AddScoped<CreateCategoryHandler>();
        services.AddScoped<UpdateCategoryHandler>();
        services.AddScoped<DeleteCategoryHandler>();

        services.AddScoped<GetCategoriesHandler>();
        services.AddScoped<GetCategoryByIdHandler>();


        // ============================
        // Documents
        // ============================

        services.AddScoped<CreateDocumentValidator>();
        services.AddScoped<UpdateDocumentValidator>();
        services.AddScoped<DeleteDocumentValidator>();
        services.AddScoped<CreateDocumentHandler>();
        services.AddScoped<UpdateDocumentHandler>();
        services.AddScoped<DeleteDocumentHandler>();

        services.AddScoped<GetDocumentsHandler>();
        services.AddScoped<GetDocumentByIdHandler>();
        services.AddScoped<DownloadDocumentHandler>();


        // ============================
        // Users
        // ============================

        services.AddScoped<CreateUserValidator>();
        services.AddScoped<CreateUserHandler>();
        services.AddScoped<BootstrapAdminHandler>();

        services.AddScoped<PromoteUserToAdminValidator>();
        services.AddScoped<PromoteUserToAdminHandler>();

        services.AddScoped<UpdateUserValidator>();
        services.AddScoped<UpdateUserHandler>();

        services.AddScoped<DeleteUserHandler>();

        services.AddScoped<GetUsersHandler>();
        services.AddScoped<GetUserByIdHandler>();


        // ============================
        // Authentication
        // ============================

        services.AddScoped<LoginValidator>();
        services.AddScoped<LoginHandler>();


        // ============================
        // OCR
        // ============================

        services.AddScoped<ExtractTextValidator>();
        services.AddScoped<ExtractTextHandler>();


        // ============================
        // AI
        // ============================

        services.AddScoped<AnalyzeDocumentValidator>();
        services.AddScoped<AnalyzeDocumentHandler>();


        return services;
    }
}
