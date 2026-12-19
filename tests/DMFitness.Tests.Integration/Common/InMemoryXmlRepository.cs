using System.Collections.Concurrent;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace DMFitness.Tests.Integration.Common;

/// <summary>
///		Keeps one host's Data Protection keys in memory, for hosts whose database is unreachable.
/// </summary>
public sealed class InMemoryXmlRepository
	: IXmlRepository
{
	private readonly ConcurrentQueue<XElement> _elements = new();

	/// <summary>
	///		Returns a copy of every stored element.
	/// </summary>
	/// <returns>
	///		The elements, in the order they were stored.
	/// </returns>
	public IReadOnlyCollection<XElement> GetAllElements() =>
		[
			.. _elements.Select(element =>
				new XElement(element))
		];

	/// <summary>
	///		Stores a copy of an element.
	/// </summary>
	/// <param name="element">
	///		The element to store.
	/// </param>
	/// <param name="friendlyName">
	///		The element's friendly name, which is not kept.
	/// </param>
	public void StoreElement(
		XElement element,
		string friendlyName) =>
			_elements.Enqueue(new XElement(element));
}
