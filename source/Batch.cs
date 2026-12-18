namespace DQMJoker3Pro;

internal sealed class Batch
{
    readonly List<(Stock Item,uint Before,uint After)> changes = new();
    public int Count => changes.Count;
    public Batch(IEnumerable<Stock> entries,string category,uint action)
    {
        if(category is not ("Consumibles" or "Libros de habilidades" or "Materiales" or "Clave")
            || action is not (1 or 99 or 900))throw new ArgumentException();
        foreach(var item in entries.Where(x=>x.Editable && x.Category==category))
        {
            uint before=item.Quantity, after=Math.Min(item.Limit,action==1?before+1:action);
            if(before!=after)changes.Add((item,before,after));
        }
    }
    public void Apply(){foreach(var c in changes)c.Item.Quantity=c.After;}
    public int Undo()
    {
        int count=0;
        foreach(var c in changes)
            if(c.Item.Quantity==c.After){c.Item.Quantity=c.Before;count++;}
        return count;
    }
}
