# Introduction 
TODO: Give a short introduction of your project. Let this section explain the objectives or the motivation behind this project. 

# Getting Started
TODO: Guide users through getting your code up and running on their own system. In this section you can talk about:
1.	Installation process
2.	Software dependencies
3.	Latest releases
4.	API references

# Build and Test
TODO: Describe and show how to build your code and run the tests. 

# Contribute
TODO: Explain how other users and developers can contribute to make your code better. 

If you want to learn more about creating good readme files then refer the following [guidelines](https://docs.microsoft.com/en-us/azure/devops/repos/git/create-a-readme?view=azure-devops). You can also seek inspiration from the below readme files:
- [ASP.NET Core](https://github.com/aspnet/Home)
- [Visual Studio Code](https://github.com/Microsoft/vscode)
- [Chakra Core](https://github.com/Microsoft/ChakraCore)

DEFINICION DE PUERTOS POR DOMINIO
----------------------------------

GRPC: 5000
HTTP: 7000

DEFINICION DE DOMINIOS  GRPC            HTTP
-----------------------------------------------
1. AUTENTICACION:       5001            7001
2. PERFILES:            5002            7002
3. USUARIOS:            5003            7003
4. MENU:                5004            7004
5. REPORTES:            5005            7005
6. CATALOGOS:           5006            7006
7. BLOB STORAGE:        5010            7010
8. SEGURIDAD:           5009            7009
9. REQUERIMIENTOS:      (sin asignar)   7011
10. CONEXION EXTERNA:   (solo proxy)    7012
