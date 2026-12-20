using NooksApi.Constants;

namespace NooksApi.Dtos.Likes;

public sealed record MyLikesQuery(
    int Page = PaginationConstants.FirstPage,
    int PageSize = PaginationConstants.DefaultPageSize);
