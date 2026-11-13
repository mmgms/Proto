using System.Collections.Generic;

namespace DataStructures;
public class Graph<T>
{
	private Dictionary<T, List<T>> data=[];

	public void addNode(T node)
	{
		data[node] = [];
	}

	public IEnumerable<T> getNodes()
	{
		foreach (var (key, value) in data)
		{
			yield return key;
		}
	}

	public void removeNode(T node)
	{
		data.Remove(node);
		foreach (var (key, value) in data)
		{
			value.Remove(node);
		}
	} 

	public void addConnection(T a, T b, bool bidirectional = true)
	{
		if (!data.ContainsKey(a))
		{
			data[a] = [];
		}
		if (!data.ContainsKey(b))
		{
			data[b] = [];
		}
		data[a].Add(b);
		if (bidirectional)
		{
			data[b].Add(a);
		}
	}

	public void removeConnection(T a, T b, bool bidirectional = true)
	{
		data[a].Remove(b);
		if (bidirectional)
		{
			data[b].Remove(a);
		}
	}

	public IEnumerable<T> getNeighBours(T a)
	{
		foreach (var neigh in data[a])
		{
			yield return neigh;
		}
	}
}