using System;
using ABCRetailer.Functions.Entities;
using ABCRetailers.Entities;
using ABCRetailers.Models;

namespace ABCRetailers.Helpers
{
    public static class Map
    {
        // -------------------------------
        // Customer
        // -------------------------------
        public static CustomerEntity ToEntity(CustomerDto dto)
        {
            return new CustomerEntity("CustomerPartition", dto.Id ?? Guid.NewGuid().ToString())
            {
                Name = dto.Name,
                Email = dto.Email
            };
        }

        public static CustomerDto ToDto(CustomerEntity entity)
        {
            return new CustomerDto
            {
                Id = entity.RowKey,
                Name = entity.Name,
                Email = entity.Email
            };
        }

        // -------------------------------
        // Product
        // -------------------------------
        public static ProductEntity ToEntity(ProductDto dto)
        {
            return new ProductEntity("ProductPartition", dto.Id ?? Guid.NewGuid().ToString())
            {
                Name = dto.Name,
                Price = dto.Price,
                StockQuantity = dto.StockQuantity
            };
        }

        public static ProductDto ToDto(ProductEntity entity)
        {
            return new ProductDto
            {
                Id = entity.RowKey,
                Name = entity.Name,
                Price = entity.Price,
                StockQuantity = entity.StockQuantity
            };
        }

        // -------------------------------
        // Order
        // -------------------------------
        public static OrderEntity ToEntity(OrderDto dto)
        {
            return new OrderEntity("OrderPartition", dto.Id ?? Guid.NewGuid().ToString())
            {
                CustomerId = dto.CustomerId,
                OrderDate = dto.OrderDate,
                Status = dto.Status,
                TotalAmount = dto.TotalAmount
            };
        }

        public static OrderDto ToDto(OrderEntity entity)
        {
            return new OrderDto
            {
                Id = entity.RowKey,
                CustomerId = entity.CustomerId,
                OrderDate = entity.OrderDate,
                Status = entity.Status,
                TotalAmount = entity.TotalAmount
            };
        }
    }
}
