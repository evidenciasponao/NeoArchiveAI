using NeoArchiveAI.Application.Abstractions.Persistence;
using NeoArchiveAI.Application.Exceptions;

namespace NeoArchiveAI.Application.Categories.Commands.DeleteCategory;

public class DeleteCategoryHandler
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly DeleteCategoryValidator _validator;

    public DeleteCategoryHandler(
        ICategoryRepository categoryRepository,
        IUnitOfWork unitOfWork,
        DeleteCategoryValidator validator)
    {
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<DeleteCategoryResponse?> Handle(
        DeleteCategoryCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = validation.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.ErrorMessage).ToArray());

            throw new ValidationException(errors);
        }

        var category = await _categoryRepository.GetByIdAsync(command.Id);

        if (category is null)
        {
            return null;
        }

        category.Delete();

        await _categoryRepository.UpdateAsync(category);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new DeleteCategoryResponse(category.Id);
    }
}
