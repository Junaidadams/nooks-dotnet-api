using FluentValidation;
using NooksApi.Constants;
using NooksApi.Dtos.Likes;

namespace NooksApi.Validators.Likes;

public class MyLikesQueryValidator : AbstractValidator<MyLikesQuery>
{
    public MyLikesQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(PaginationConstants.FirstPage);
        RuleFor(x => x.PageSize).InclusiveBetween(PaginationConstants.MinPageSize, PaginationConstants.MaxPageSize);
    }
}
