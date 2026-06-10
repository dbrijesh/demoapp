FROM public.ecr.aws/lambda/dotnet:8 AS build
WORKDIR /src
COPY src/HealthReportLambda/ .
RUN dotnet publish -c Release -o /app/publish

FROM public.ecr.aws/lambda/dotnet:8
COPY --from=build /app/publish ${LAMBDA_TASK_ROOT}
CMD ["HealthReportLambda::HealthReportLambda.Function::FunctionHandler"]
