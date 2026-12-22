using System.Collections.Generic;
using System.Threading.Tasks;
using NewsApp.News;
using Volo.Abp.Application.Services;

namespace NewsApp.ReadingLists
{
    public interface IReadingListAppService : IApplicationService
    {
        Task<List<ReadingListDto>> GetListAsync();
        Task<List<NewsDto>> GetNewsAsync(int id);
        Task<ReadingListDto> CreateAsync(CreateUpdateReadingListDto input);
        Task<ReadingListDto> UpdateAsync(int id, CreateUpdateReadingListDto input);
        Task DeleteAsync(int id);
        Task<ReadingListDto> AddNewsAsync(int id, int newsId);
        Task<ReadingListDto> RemoveNewsAsync(int id, int newsId);
    }
}