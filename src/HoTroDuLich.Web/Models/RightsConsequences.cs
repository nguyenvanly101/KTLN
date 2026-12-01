using HoTroDuLich.Web.Domain;
namespace HoTroDuLich.Web.Models;
public record RightsConsequences(NhaCungCapDichVu Provider,string Operation,int Services,int Unpublished,int StoppedRequests,int PreservedAgreements,int Branches=0); // Branches: số cơ sở đã công bố của NCC (đặc tả 4.419)
