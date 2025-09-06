using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using BasarStajApp.Entity;
using BasarStajApp.DTOs;
using BasarStajApp.Resources;

namespace BasarStajApp.Services
{
    public class PointService : IPointService
    {
        private static List<Point> liste = new List<Point>();
        private static int currentId = 1;

        public async Task<Response> GetAll()
        {
            var data = liste
                .Select(p => new PointReadDto { Id = p.Id, Name = p.Name, WKT = p.WKT })
                .ToList();

            return await Task.FromResult(new Response
            {
                Data = data,
                Success = true,
                Message = Messages.AllPointsListed
            });
        }

        public async Task<Response> GetById(int id)
        {
            var point = liste.FirstOrDefault(p => p.Id == id);
            if (point == null)
                return await Task.FromResult(new Response { Success = false, Message = Messages.PointNotFound });

            var dto = new PointReadDto { Id = point.Id, Name = point.Name, WKT = point.WKT };
            return await Task.FromResult(new Response { Data = dto, Success = true, Message = Messages.PointFound });
        }

        public async Task<Response> Add(PointCreateDto dto)
        {
            if (!IsValidWkt(dto.WKT))
                return await Task.FromResult(new Response { Success = false, Message = Messages.InvalidWkt });

            var point = new Point
            {
                Id = currentId++,
                Name = dto.Name,
                WKT = dto.WKT
            };

            liste.Add(point);

            var read = new PointReadDto { Id = point.Id, Name = point.Name, WKT = point.WKT };
            return await Task.FromResult(new Response { Data = read, Success = true, Message = Messages.PointAddedSuccess });
        }

        public async Task<Response> Update(int id, PointUpdateDto dto)
        {
            var existing = liste.FirstOrDefault(p => p.Id == id);
            if (existing == null)
                return await Task.FromResult(new Response { Success = false, Message = Messages.PointNotFound });

            if (!IsValidWkt(dto.WKT))
                return await Task.FromResult(new Response { Success = false, Message = Messages.InvalidWkt });

            existing.Name = dto.Name;
            existing.WKT = dto.WKT;

            var read = new PointReadDto { Id = existing.Id, Name = existing.Name, WKT = existing.WKT };
            return await Task.FromResult(new Response { Data = read, Success = true, Message = Messages.PointUpdatedSuccess });
        }

        public async Task<Response> Delete(int id)
        {
            var point = liste.FirstOrDefault(p => p.Id == id);
            if (point == null)
                return await Task.FromResult(new Response { Success = false, Message = Messages.PointNotFound });

            liste.Remove(point);
            return await Task.FromResult(new Response { Data = true, Success = true, Message = Messages.PointDeletedSuccess });
        }

        public async Task<Response> AddRange(List<PointCreateDto> dtos)
        {
            var added = new List<PointReadDto>();

            foreach (var dto in dtos)
            {
                if (!IsValidWkt(dto.WKT)) continue;

                var point = new Point
                {
                    Id = currentId++,
                    Name = dto.Name,
                    WKT = dto.WKT
                };

                liste.Add(point);
                added.Add(new PointReadDto { Id = point.Id, Name = point.Name, WKT = point.WKT });
            }

            return await Task.FromResult(new Response { Data = added, Success = true, Message = Messages.PointAddedSuccess });
        }

        private bool IsValidWkt(string wkt)
        {
            if (string.IsNullOrWhiteSpace(wkt)) return false;

            // Point: POINT(x y)
            if (wkt.TrimStart().StartsWith("POINT", StringComparison.OrdinalIgnoreCase))
            {
                return true; // Nokta için çok basit kontrol
            }

            // LineString: LINESTRING(x1 y1, x2 y2, ...)
            if (wkt.TrimStart().StartsWith("LINESTRING", StringComparison.OrdinalIgnoreCase))
            {
                return true; // Basit kontrol, parse hatası WKTReader'da yakalanacak
            }

            // Polygon: POLYGON((x1 y1, x2 y2, ..., x1 y1))
            if (wkt.TrimStart().StartsWith("POLYGON", StringComparison.OrdinalIgnoreCase))
            {
                return true; // Başlık kontrolü yeterli
            }

            return false; // Diğerleri geçersiz
        }

    }
}






