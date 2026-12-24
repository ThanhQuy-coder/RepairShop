namespace RepairShop.Infrastructure.Modules.AIAdvisory;

public interface IAICircuitBreaker
{
    bool CanExecute();
    void RecordSuccess();
    void RecordFailure();
}