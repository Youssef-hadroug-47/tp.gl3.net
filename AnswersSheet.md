Q1: after implementing the genericRespoitory constructor with DbContext as a parameter, i got an InvalidOperationException. This error could be explained by having two different contexts and neither is DbContext as only ApplicationDbContext and RentalDbContext are registered in AddDbContext. A personal solution is to request both contexts in the constructor and dispatch accordingly to the given model. Another solution of specifying the context generically causes services to interact with the infrastructure layer whom they are not supposed to access it.

Q2: both calling SaveChangesAsync() in a service or lock it in a seperate class called UnitOfWork are the right choice here as services call cause multiple changes in the contrast of a repository.

Q3: GenericRepository is based on DbContext class children, and MongoDb is not one of them, so many properties may exist in one but not in the other.

Q4: A join is only possible between tables of the same database, yet Rental and Movie are not. We can here query the customer rental history, then query the movies ids and using them we can retrieve the title. So we used two sql queries without falling in the N+1 problem. 

Q5: Services depend on repositories which depend on context, and contexts are scoped, so a singleton service will cause inconsistency as DbContext is not thread-safe. This is exactly the pattern described in captive dependency.

Q6: Creating a new context is the right choice imo because different contexts depends on it so choosing one of the existing contexts instead of another can't be justified as we are seperating the concerns.

Q7: When i swapped the use.Authentication() and use.Authorization() and during an autheticated session, pages that require user authentication redirect to login. This can be explained by authorization needs authentication so when it is called first it won't work properly.

Q8: A lazy customer creation tolerates fails during first registration and delegates it to the first movie location: this is a solid choice as customer creation failure should not be a bottleneck.

Q9: an authenticated user without admin role is redirect to "Access Denied" page while an unauthenticated user is redirected to login

Q10:the rowVersion protects a read row from modification using a timestamp while ConcurrencyCheck protects only a column by verifying that its current value did not change in One sql query, but ConcurrencyCheck has a problem called "ABA" this is when someone changes a value to Y then revert to X.

Q11: this is a failure in authorazation layer but with users having the same role.
