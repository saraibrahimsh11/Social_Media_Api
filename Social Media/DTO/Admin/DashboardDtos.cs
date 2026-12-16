namespace Social_Media.DTO.Admin
{
    public record DashboardStatsDto(
        int TotalUsers,
        int TotalProfiles,
        int TotalPosts,
        int TotalComments,
        int TotalLikes,
        int TotalFollows,
        int TotalStories,
        int TotalStoryViews,
        int TotalMessages);

    public record ChartPointDto(string Label, int Value);

    public record PostsVsStoriesDto(int Posts, int Stories);

    public record LatestUserDto(string Id, string UserName, string FullName, string? Email, string? ProfileImageUrl, DateTime CreatedAt);

    public record LatestPostDto(int Id, string? Caption, string ImageUrl, string UserId, string UserName, int LikesCount, int CommentsCount, DateTime CreatedAt);

    public record DashboardDto(
        DashboardStatsDto Stats,
        List<ChartPointDto> UsersGrowth,
        PostsVsStoriesDto PostsVsStories,
        List<ChartPointDto> PostsActivity,
        List<LatestUserDto> LatestUsers,
        List<LatestPostDto> LatestPosts);
}
