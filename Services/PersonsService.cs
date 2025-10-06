using System.Diagnostics;
using System.Runtime.InteropServices.Marshalling;
using Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RepositoryContracts;
using ServiceContracts;
using ServiceContracts.DTO;
using ServiceContracts.Enums;
using Services.Helpers;

namespace Services
{
    public class PersonsService : IPersonsService
    {
        private readonly ILogger<PersonsService> _logger;
        private readonly IPersonsRepository _personsRepository;
        

        public PersonsService(IPersonsRepository personsRepository, ILogger<PersonsService> logger)
        {
            _personsRepository = personsRepository;
            _logger = logger;
        }

        public async Task<PersonResponse> AddPerson(PersonAddRequest? personAddRequest)
        {
            //Check if argument is null
            if (personAddRequest is null)
                throw new ArgumentNullException(nameof(personAddRequest));

            //check PersonName (this is more validations are now being done with model validations)
            //if (string.IsNullOrEmpty(personAddRequest.PersonName))
            //    throw new ArgumentException(nameof(personAddRequest));

            ValidationHelper.ModelValidation(personAddRequest);

            //convert personAddRequest to Person type
            Person person = personAddRequest.ToPerson();
            person.PersonID = Guid.NewGuid();

            //add Person to persons lisst
            await _personsRepository.AddPerson(person);
            

            //Convert Person object to PersonResponse type
            return ConvertPersonToPersonResponse(person);

        }

        public async Task<List<PersonResponse>> GetAllPersons()
        {
            _logger.LogInformation("GetAllPersons() of Persons service.");
            var persons = await _personsRepository.GetAllPersons();
            return persons.Select(p => ConvertPersonToPersonResponse(p)).ToList();
            
        }

        public async Task<PersonResponse?> GetPersonByPersonID(Guid? personID)
        {
            if (personID == null) return null;

            //Person? person = await _db.Persons.Include("Country").FirstOrDefaultAsync(p => p.PersonID == personID);
            Person? person = await _personsRepository.GetPersonByPersonID(personID.Value);
            if (person == null) return null;

            return ConvertPersonToPersonResponse(person);
        }

        private PersonResponse ConvertPersonToPersonResponse(Person person)
        {
            //Convert Person object to PersonResponse type
            PersonResponse personResponse = person.ToPersonResponse();
            //personResponse.Country = _countriesService.GetCountryByCountryID(person.CountryID)?.CountryName;
            personResponse.Country = person.Country?.CountryName;
            return personResponse;
        }

        public async Task<List<PersonResponse>> GetFilteredPersons(string searchBy, string? searchString)
        {
            _logger.LogInformation($"Logging for GetFilteredPersons() SearchBy: {searchBy} & SearchString:{searchString}");
            
            
            List<Person> persons = searchBy switch
            {
                nameof(PersonResponse.PersonName) =>
                    await _personsRepository.GetFilteredPersons(p =>
                        p.PersonName.Contains(searchString)),

                nameof(PersonResponse.Email) =>
                    await _personsRepository.GetFilteredPersons(p =>
                        p.Email.Contains(searchString)),

                nameof(PersonResponse.DateOfBirth) =>
                    await _personsRepository.GetFilteredPersons(p =>
                        p.DateOfBirth.Value.ToString("dd MMMM yyyy")
                            .Contains(searchString)),

                nameof(PersonResponse.Gender) =>
                    await _personsRepository.GetFilteredPersons(p =>
                        p.Gender.Contains(searchString)),

                nameof(PersonResponse.CountryID) =>
                    await _personsRepository.GetFilteredPersons(p =>
                        p.Country.CountryName.Contains(searchString)),

                nameof(PersonResponse.Address) =>
                    await _personsRepository.GetFilteredPersons(p =>
                        p.Address.Contains(searchString)),

                _ => await _personsRepository.GetAllPersons()

            };

            return persons.Select(p => p.ToPersonResponse()).ToList();

        }

        public async Task<List<PersonResponse>> GetSortedPersons(List<PersonResponse> allPersons, string sortBy, SortOrderOptions sortOrder)
        {
            _logger.LogInformation("Logging GetSortedPersons()");
            if (string.IsNullOrEmpty(sortBy))
                return allPersons;

            List<PersonResponse> sortedPersons = (sortBy, sortOrder) switch
            {
                (nameof(PersonResponse.PersonName), SortOrderOptions.ASC) => allPersons
                    .OrderBy(p => p.PersonName, StringComparer.OrdinalIgnoreCase).ToList(),
                (nameof(PersonResponse.PersonName), SortOrderOptions.DESC) => allPersons
                    .OrderByDescending(p => p.PersonName, StringComparer.OrdinalIgnoreCase).ToList(),

                (nameof(PersonResponse.Email), SortOrderOptions.ASC) => allPersons
                    .OrderBy(p => p.Email, StringComparer.OrdinalIgnoreCase).ToList(),
                (nameof(PersonResponse.Email), SortOrderOptions.DESC) => allPersons
                    .OrderByDescending(p => p.Email, StringComparer.OrdinalIgnoreCase).ToList(),

                (nameof(PersonResponse.DateOfBirth), SortOrderOptions.ASC) => allPersons.OrderBy(p => p.DateOfBirth)
                    .ToList(),
                (nameof(PersonResponse.DateOfBirth), SortOrderOptions.DESC) => allPersons
                    .OrderByDescending(p => p.DateOfBirth).ToList(),

                (nameof(PersonResponse.Age), SortOrderOptions.ASC) => allPersons.OrderBy(p => p.Age).ToList(),
                (nameof(PersonResponse.Age), SortOrderOptions.DESC) =>
                    allPersons.OrderByDescending(p => p.Age).ToList(),

                (nameof(PersonResponse.Gender), SortOrderOptions.ASC) => allPersons
                    .OrderBy(p => p.Gender, StringComparer.OrdinalIgnoreCase).ToList(),
                (nameof(PersonResponse.Gender), SortOrderOptions.DESC) => allPersons
                    .OrderByDescending(p => p.Gender, StringComparer.OrdinalIgnoreCase).ToList(),

                (nameof(PersonResponse.Country), SortOrderOptions.ASC) => allPersons
                    .OrderBy(p => p.Country, StringComparer.OrdinalIgnoreCase).ToList(),
                (nameof(PersonResponse.Country), SortOrderOptions.DESC) => allPersons
                    .OrderByDescending(p => p.Country, StringComparer.OrdinalIgnoreCase).ToList(),

                (nameof(PersonResponse.Address), SortOrderOptions.ASC) => allPersons
                    .OrderBy(p => p.Address, StringComparer.OrdinalIgnoreCase).ToList(),
                (nameof(PersonResponse.Address), SortOrderOptions.DESC) => allPersons
                    .OrderByDescending(p => p.Address, StringComparer.OrdinalIgnoreCase).ToList(),

                (nameof(PersonResponse.ReceiveNewsLetters), SortOrderOptions.ASC) => allPersons
                    .OrderBy(p => p.ReceiveNewsLetters).ToList(),
                (nameof(PersonResponse.ReceiveNewsLetters), SortOrderOptions.DESC) => allPersons
                    .OrderByDescending(p => p.ReceiveNewsLetters).ToList(),

                _ => allPersons

            };

            return sortedPersons;

        }

        public async Task<PersonResponse> UpdatePerson(PersonUpdateRequest? personUpdateRequest)
        {
            // Validate input
            if (personUpdateRequest is null)
                throw new ArgumentNullException(nameof(personUpdateRequest));

            ValidationHelper.ModelValidation(personUpdateRequest);

            // Find the person to update
            Person? existingPerson = await _personsRepository.GetPersonByPersonID(personUpdateRequest.PersonID);
            if (existingPerson is null)
                throw new ArgumentException("Person with the given ID does not exist.");

            // Update properties
            existingPerson.PersonName = personUpdateRequest.PersonName;
            existingPerson.Email = personUpdateRequest.Email;
            existingPerson.DateOfBirth = personUpdateRequest.DateOfBirth;
            existingPerson.Gender = personUpdateRequest.Gender?.ToString();
            existingPerson.Address = personUpdateRequest.Address;
            existingPerson.ReceiveNewsLetters = personUpdateRequest.ReceiveNewsLetters;
            existingPerson.CountryID = personUpdateRequest.CountryID;

            await _personsRepository.UpdatePerson(existingPerson);
            // Return updated response
            //return ConvertPersonToPersonResponse(existingPerson);
            return ConvertPersonToPersonResponse(existingPerson);
        }

        public async Task<bool> DeletePerson(Guid? personID)
        {
            if(personID is null)
                throw new ArgumentNullException(nameof(personID));

            Person? person=await _personsRepository.GetPersonByPersonID(personID.Value);
            if (person is null)
                return false;

            await _personsRepository.DeletePersonByPersonID(personID.Value);
            return true;
        }
    }
}
