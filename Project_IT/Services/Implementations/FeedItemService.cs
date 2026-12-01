using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using log4net;
using Project_IT.Helpers;
using Project_IT.Models;
using Project_IT.Services.Interfaces;

namespace Project_IT.Services.Implementations
{
    public class FeedItemService : IFeedItemService
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(FeedItemService));
        private readonly ApplicationDbContext _db;
        private readonly ISitemapService _sitemapService;

        public FeedItemService(ApplicationDbContext db, ISitemapService sitemapService)
        {
            _db = db;
            _sitemapService = sitemapService;
        }

        public IEnumerable<FeedItem> GetAllFeedItems()
        {
            try
            {
                return _db.FeedItems.OrderByDescending(f => f.CreatedOn).ToList();
            }
            catch (Exception ex)
            {
                log.Error("Error fetching all feed items: " + ex.Message, ex);
                throw;
            }
        }

        public FeedItem GetFeedItemById(int id)
        {
            try
            {
                return _db.FeedItems.Find(id);
            }
            catch (Exception ex)
            {
                log.Error($"Error fetching feed item with ID {id}: " + ex.Message, ex);
                throw;
            }
        }

        public void CreateFeedItem(FeedItem feedItem)
        {
            try
            {
                feedItem.Description = HtmlSanitizerHelper.Sanitize(feedItem.Description);
                feedItem.DescriptionEn = HtmlSanitizerHelper.Sanitize(feedItem.DescriptionEn);
                _db.FeedItems.Add(feedItem);
                _db.SaveChanges();

                _sitemapService?.RegenerateSitemap();
            }
            catch (Exception ex)
            {
                log.Error("Error creating feed item: " + ex.Message, ex);
                throw;
            }
        }

        public void UpdateFeedItem(FeedItem feedItem)
        {
            try
            {
                var existing = _db.FeedItems.Find(feedItem.Id);
                if (existing == null)
                {
                    throw new KeyNotFoundException($"FeedItem with ID {feedItem.Id} was not found.");
                }

                existing.Title = feedItem.Title;
                existing.TitleEn = feedItem.TitleEn;
                existing.Subtitle = feedItem.Subtitle;
                existing.SubtitleEn = feedItem.SubtitleEn;
                existing.Description = HtmlSanitizerHelper.Sanitize(feedItem.Description);
                existing.DescriptionEn = HtmlSanitizerHelper.Sanitize(feedItem.DescriptionEn);
                existing.ImageUrl = feedItem.ImageUrl;
                existing.Category = feedItem.Category;
                existing.LabelBadge = feedItem.LabelBadge;
                existing.LabelBadgeEn = feedItem.LabelBadgeEn;
                existing.OfferText = feedItem.OfferText;
                existing.OfferTextEn = feedItem.OfferTextEn;
                existing.ButtonText = feedItem.ButtonText;
                existing.ButtonTextEn = feedItem.ButtonTextEn;
                existing.ActionUrl = feedItem.ActionUrl;
                existing.ValidTo = feedItem.ValidTo;
                existing.IsFeatured = feedItem.IsFeatured;
                existing.IsPublished = feedItem.IsPublished;
                existing.GalleryPath = feedItem.GalleryPath;

                _db.SaveChanges();

                _sitemapService?.RegenerateSitemap();
            }
            catch (Exception ex)
            {
                log.Error($"Error updating feed item with ID {feedItem?.Id}: " + ex.Message, ex);
                throw;
            }
        }

        public void DeleteFeedItem(int id)
        {
            try
            {
                var feedItem = _db.FeedItems.Find(id);
                if (feedItem != null)
                {
                    _db.FeedItems.Remove(feedItem);
                    _db.SaveChanges();

                    _sitemapService?.RegenerateSitemap();
                }
            }
            catch (Exception ex)
            {
                log.Error($"Error deleting feed item with ID {id}: " + ex.Message, ex);
                throw;
            }
        }
    }
}
