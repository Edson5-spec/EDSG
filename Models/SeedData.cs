using EDSG.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace EDSG.Models {
    public static class SeedData {
        public static async Task Initialize(AppDbContext context, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager) {

            Console.WriteLine("=== SEED DATA INICIANDO ===");

            // Testar conexão
            try {
                var canConnect = await context.Database.CanConnectAsync();
                Console.WriteLine($"Conexão com BD: {(canConnect ? "✓ OK" : "✗ FALHOU")}");
            } catch (Exception ex) {
                Console.WriteLine($"ERRO de conexão: {ex.Message}");
                return;
            }

            // ============================================
            // 1. CRIAR ROLES
            // ============================================
            Console.WriteLine("Criando roles...");

            string[] roles = { "Admin", "Professional", "Client" };
            foreach (var role in roles) {
                if (!await roleManager.RoleExistsAsync(role)) {
                    await roleManager.CreateAsync(new IdentityRole(role));
                    Console.WriteLine($"✓ Role '{role}' criada");
                } else {
                    Console.WriteLine($"✓ Role '{role}' já existe");
                }
            }

            // ============================================
            // 2. CRIAR ADMIN USER (para dagloriaedson257)
            // ============================================
            Console.WriteLine("Criando admin user...");

            var adminEmail = "dagloriaedson257+admin@gmail.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);

            if (adminUser == null) {
                adminUser = new ApplicationUser {
                    UserName = adminEmail,
                    Email = adminEmail,
                    Nome = "Administrador Sistema",
                    Localizacao = "Lisboa, Portugal",
                    Categoria = "Administração",
                    Especialidade = "Gestão de Sistema",
                    PrecoBase = 0,
                    Bio = "Administrador do sistema EDSG",
                    IsAdmin = true,
                    IsPremium = true,
                    IsActive = true,
                    EmailConfirmed = true,
                    DataRegistro = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(adminUser, "Admin123!");
                if (result.Succeeded) {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                    await userManager.AddToRoleAsync(adminUser, "Professional");
                    await userManager.AddToRoleAsync(adminUser, "Client");
                    Console.WriteLine("✓ Admin user criado: dagloriaedson257+admin@gmail.com / Admin123!");
                } else {
                    Console.WriteLine("✗ Erro ao criar admin user:");
                    foreach (var error in result.Errors) {
                        Console.WriteLine($"  - {error.Description}");
                    }
                }
            } else {
                Console.WriteLine("✓ Admin user já existe");
            }

            // ============================================
            // 3. CRIAR PROFISSIONAIS (40 NO TOTAL)
            // ============================================
            Console.WriteLine("Criando 40 profissionais...");

            var professionals = new[]
            {
                // ===== PROFISSÕES DIGITAIS (20) =====
                // TECNOLOGIA (4)
                new {
                    Email = "dagloriaedson257+tecnologia1@gmail.com",
                    Nome = "João Silva",
                    Localizacao = "Lisboa",
                    Categoria = "Tecnologia",
                    Especialidade = "Desenvolvimento Web",
                    PrecoBase = 35m,
                    Bio = "Desenvolvedor full-stack com 8 anos de experiência. Especialista em .NET, React, Node.js e arquitetura de software. Criação de sites, e-commerces e sistemas personalizados.",
                    IsPremium = true
                },
                new {
                    Email = "dagloriaedson257+tecnologia2@gmail.com",
                    Nome = "Maria Santos",
                    Localizacao = "Porto",
                    Categoria = "Tecnologia",
                    Especialidade = "Desenvolvimento Mobile",
                    PrecoBase = 40m,
                    Bio = "Especialista em aplicativos mobile com Flutter, React Native e Swift. Desenvolvimento de apps para iOS e Android, com foco em experiência do usuário.",
                    IsPremium = false
                },
                new {
                    Email = "dagloriaedson257+tecnologia3@gmail.com",
                    Nome = "Rafael Gomes",
                    Localizacao = "Lisboa",
                    Categoria = "Tecnologia",
                    Especialidade = "Desenvolvimento Back-end",
                    PrecoBase = 45m,
                    Bio = "Especialista em back-end com Java, Spring Boot, C# e Node.js. Criação de APIs, microsserviços e integrações complexas.",
                    IsPremium = true
                },
                new {
                    Email = "dagloriaedson257+tecnologia4@gmail.com",
                    Nome = "Camila Rodrigues",
                    Localizacao = "Porto",
                    Categoria = "Tecnologia",
                    Especialidade = "Especialista em Cloud",
                    PrecoBase = 50m,
                    Bio = "Arquiteta de soluções cloud com AWS, Azure e Google Cloud. Migração para nuvem, otimização de custos e segurança.",
                    IsPremium = true
                },

                // DESIGN (4)
                new {
                    Email = "dagloriaedson257+design1@gmail.com",
                    Nome = "Sofia Martins",
                    Localizacao = "Lisboa",
                    Categoria = "Design",
                    Especialidade = "UI/UX Design",
                    PrecoBase = 45m,
                    Bio = "Designer especializada em interfaces modernas e experiência do utilizador. Criação de wireframes, protótipos interativos e design de apps e websites.",
                    IsPremium = true
                },
                new {
                    Email = "dagloriaedson257+design2@gmail.com",
                    Nome = "Carlos Ferreira",
                    Localizacao = "Braga",
                    Categoria = "Design",
                    Especialidade = "Design Gráfico",
                    PrecoBase = 30m,
                    Bio = "Criação de identidade visual, logotipos, cartões de visita, banners, panfletos e materiais para redes sociais. Especialista em Photoshop e Illustrator.",
                    IsPremium = false
                },
                new {
                    Email = "dagloriaedson257+design3@gmail.com",
                    Nome = "Lucas Mendes",
                    Localizacao = "Lisboa",
                    Categoria = "Design",
                    Especialidade = "Motion Design",
                    PrecoBase = 40m,
                    Bio = "Motion designer especializado em animações, vinhetas, vídeos explicativos e motion graphics para redes sociais.",
                    IsPremium = false
                },
                new {
                    Email = "dagloriaedson257+design4@gmail.com",
                    Nome = "Beatriz Nunes",
                    Localizacao = "Braga",
                    Categoria = "Design",
                    Especialidade = "Design de Produto",
                    PrecoBase = 55m,
                    Bio = "Designer de produto físico e digital. Criação de embalagens, produtos e experiência do usuário com produtos.",
                    IsPremium = true
                },

                // MARKETING (4)
                new {
                    Email = "dagloriaedson257+marketing1@gmail.com",
                    Nome = "Ana Costa",
                    Localizacao = "Porto",
                    Categoria = "Marketing",
                    Especialidade = "SEO e Marketing Digital",
                    PrecoBase = 40m,
                    Bio = "Especialista em SEO, Google Ads, Facebook Ads e estratégias de conteúdo. Ajuda empresas a aparecerem nas primeiras posições do Google.",
                    IsPremium = true
                },
                new {
                    Email = "dagloriaedson257+marketing2@gmail.com",
                    Nome = "Ricardo Oliveira",
                    Localizacao = "Coimbra",
                    Categoria = "Marketing",
                    Especialidade = "Social Media",
                    PrecoBase = 25m,
                    Bio = "Gestão de redes sociais (Instagram, Facebook, LinkedIn, TikTok). Criação de conteúdo, agendamento de posts, análise de métricas e crescimento de audiência.",
                    IsPremium = false
                },
                new {
                    Email = "dagloriaedson257+marketing3@gmail.com",
                    Nome = "Gustavo Costa",
                    Localizacao = "Porto",
                    Categoria = "Marketing",
                    Especialidade = "Email Marketing",
                    PrecoBase = 35m,
                    Bio = "Especialista em email marketing, automação de marketing e funis de vendas. Criação de campanhas com alta taxa de conversão.",
                    IsPremium = false
                },
                new {
                    Email = "dagloriaedson257+marketing4@gmail.com",
                    Nome = "Juliana Martins",
                    Localizacao = "Coimbra",
                    Categoria = "Marketing",
                    Especialidade = "Growth Hacker",
                    PrecoBase = 60m,
                    Bio = "Growth hacker focado em crescimento acelerado de startups. Estratégias virais, aquisição de usuários e otimização de conversão.",
                    IsPremium = true
                },

                // ARQUITETURA (4)
                new {
                    Email = "dagloriaedson257+arquitetura1@gmail.com",
                    Nome = "Pedro Mendes",
                    Localizacao = "Lisboa",
                    Categoria = "Arquitetura",
                    Especialidade = "Arquitetura Residencial",
                    PrecoBase = 60m,
                    Bio = "Arquiteto especializado em projetos residenciais e comerciais. Criação de plantas 3D, acompanhamento de obra e design de interiores.",
                    IsPremium = true
                },
                new {
                    Email = "dagloriaedson257+arquitetura2@gmail.com",
                    Nome = "Carla Nunes",
                    Localizacao = "Faro",
                    Categoria = "Arquitetura",
                    Especialidade = "Design de Interiores",
                    PrecoBase = 50m,
                    Bio = "Designer de interiores com 10 anos de experiência. Projetos residenciais e comerciais, decoração, iluminação e otimização de espaços.",
                    IsPremium = false
                },
                new {
                    Email = "dagloriaedson257+arquitetura3@gmail.com",
                    Nome = "Tiago Pereira",
                    Localizacao = "Lisboa",
                    Categoria = "Arquitetura",
                    Especialidade = "Arquitetura Paisagista",
                    PrecoBase = 55m,
                    Bio = "Arquiteto paisagista especializado em jardins, áreas verdes, parques e projetos de paisagismo residencial e comercial.",
                    IsPremium = true
                },
                new {
                    Email = "dagloriaedson257+arquitetura4@gmail.com",
                    Nome = "Mariana Silva",
                    Localizacao = "Porto",
                    Categoria = "Arquitetura",
                    Especialidade = "Decoração",
                    PrecoBase = 40m,
                    Bio = "Decoradora de interiores com olhar apurado para tendências. Consultoria de decoração, escolha de móveis e harmonização de ambientes.",
                    IsPremium = false
                },

                // CONSULTORIA (4)
                new {
                    Email = "dagloriaedson257+consultoria1@gmail.com",
                    Nome = "Miguel Rodrigues",
                    Localizacao = "Lisboa",
                    Categoria = "Consultoria",
                    Especialidade = "Consultoria de Negócios",
                    PrecoBase = 70m,
                    Bio = "Consultor de negócios com MBA em Gestão. Ajuda pequenas e médias empresas a crescerem, com planejamento estratégico e otimização de processos.",
                    IsPremium = true
                },
                new {
                    Email = "dagloriaedson257+consultoria2@gmail.com",
                    Nome = "Sara Lopes",
                    Localizacao = "Porto",
                    Categoria = "Consultoria",
                    Especialidade = "Consultoria Financeira",
                    PrecoBase = 65m,
                    Bio = "Economista especializada em finanças pessoais e empresariais. Planejamento financeiro, investimentos, redução de custos e organização fiscal.",
                    IsPremium = false
                },
                new {
                    Email = "dagloriaedson257+consultoria3@gmail.com",
                    Nome = "André Santos",
                    Localizacao = "Lisboa",
                    Categoria = "Consultoria",
                    Especialidade = "Consultoria de RH",
                    PrecoBase = 65m,
                    Bio = "Consultor de RH especializado em recrutamento, desenvolvimento de carreiras, avaliação de desempenho e cultura organizacional.",
                    IsPremium = true
                },
                new {
                    Email = "dagloriaedson257+consultoria4@gmail.com",
                    Nome = "Patrícia Oliveira",
                    Localizacao = "Porto",
                    Categoria = "Consultoria",
                    Especialidade = "Consultoria de Marketing",
                    PrecoBase = 60m,
                    Bio = "Consultora de marketing estratégico para empresas. Posicionamento de marca, estratégias de mercado e plano de marketing.",
                    IsPremium = false
                },

                // FOTOGRAFIA (4)
                new {
                    Email = "dagloriaedson257+fotografia1@gmail.com",
                    Nome = "Rui Castro",
                    Localizacao = "Lisboa",
                    Categoria = "Fotografia",
                    Especialidade = "Fotografia de Eventos",
                    PrecoBase = 55m,
                    Bio = "Fotógrafo profissional especializado em casamentos, aniversários e eventos corporativos. Ensaios externos e estúdio.",
                    IsPremium = true
                },
                new {
                    Email = "dagloriaedson257+fotografia2@gmail.com",
                    Nome = "Marta Gomes",
                    Localizacao = "Porto",
                    Categoria = "Fotografia",
                    Especialidade = "Videomaker e Edição",
                    PrecoBase = 50m,
                    Bio = "Videomaker especializada em vídeos institucionais, clipes e edição profissional. Adobe Premiere, After Effects e Final Cut.",
                    IsPremium = false
                },
                new {
                    Email = "dagloriaedson257+fotografia3@gmail.com",
                    Nome = "Fábio Cardoso",
                    Localizacao = "Lisboa",
                    Categoria = "Fotografia",
                    Especialidade = "Fotografia de Produto",
                    PrecoBase = 45m,
                    Bio = "Fotógrafo especializado em e-commerce e produtos. Fotos para catálogos, lojas online e anúncios com qualidade profissional.",
                    IsPremium = true
                },
                new {
                    Email = "dagloriaedson257+fotografia4@gmail.com",
                    Nome = "Daniela Correia",
                    Localizacao = "Porto",
                    Categoria = "Fotografia",
                    Especialidade = "Edição de Fotos",
                    PrecoBase = 30m,
                    Bio = "Especialista em edição e tratamento de imagens. Photoshop, Lightroom, remoção de fundo, correção de cor e retoques.",
                    IsPremium = false
                },

                // ===== TRABALHOS MANUAIS (20) =====
                // PINTOR (2)
                new {
                    Email = "dagloriaedson257+pintor1@gmail.com",
                    Nome = "Joaquim Ferreira",
                    Localizacao = "Lisboa",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Pintor Profissional",
                    PrecoBase = 20m,
                    Bio = "Pintor com 15 anos de experiência. Pintura de interiores e exteriores, acabamentos finos, texturas e restauração de superfícies.",
                    IsPremium = true
                },
                new {
                    Email = "dagloriaedson257+pintor2@gmail.com",
                    Nome = "António Ramos",
                    Localizacao = "Porto",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Pintor de Obras",
                    PrecoBase = 18m,
                    Bio = "Pintor especializado em grandes obras e condomínios. Trabalho em altura, pintura industrial e comerciais.",
                    IsPremium = false
                },

                // CANALIZADOR (2)
                new {
                    Email = "dagloriaedson257+canalizador1@gmail.com",
                    Nome = "Manuel Costa",
                    Localizacao = "Lisboa",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Canalizador",
                    PrecoBase = 25m,
                    Bio = "Canalizador profissional. Reparação de fugas, instalação de canalizações, substituição de tubagens e desentupimentos.",
                    IsPremium = true
                },
                new {
                    Email = "dagloriaedson257+canalizador2@gmail.com",
                    Nome = "José Santos",
                    Localizacao = "Porto",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Técnico de Fugas",
                    PrecoBase = 30m,
                    Bio = "Especialista em detecção e reparação de fugas de água. Equipamento de última geração para localizar fugas sem quebrar paredes.",
                    IsPremium = true
                },

                // ELETRICISTA (2)
                new {
                    Email = "dagloriaedson257+eletricista1@gmail.com",
                    Nome = "Fernando Oliveira",
                    Localizacao = "Lisboa",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Eletricista Residencial",
                    PrecoBase = 22m,
                    Bio = "Eletricista residencial. Instalações elétricas, troca de fiação, quadros de luz, tomadas e reparos em geral.",
                    IsPremium = false
                },
                new {
                    Email = "dagloriaedson257+eletricista2@gmail.com",
                    Nome = "Rui Pereira",
                    Localizacao = "Porto",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Eletricista Industrial",
                    PrecoBase = 35m,
                    Bio = "Eletricista industrial especializado em máquinas, quadros de comando, automação industrial e manutenção elétrica.",
                    IsPremium = true
                },

                // PEDREIRO (2)
                new {
                    Email = "dagloriaedson257+pedreiro1@gmail.com",
                    Nome = "Francisco Martins",
                    Localizacao = "Lisboa",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Pedreiro",
                    PrecoBase = 20m,
                    Bio = "Pedreiro experiente em construções e reformas. Assentamento de tijolos, reboco, contrapiso e pequenas obras.",
                    IsPremium = false
                },
                new {
                    Email = "dagloriaedson257+pedreiro2@gmail.com",
                    Nome = "Carlos Teixeira",
                    Localizacao = "Porto",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Assentador de Azulejos",
                    PrecoBase = 25m,
                    Bio = "Especialista em assentamento de azulejos, porcelanatos e pastilhas. Acabamento perfeito para cozinhas, banheiros e fachadas.",
                    IsPremium = true
                },

                // MARCENEIRO (2)
                new {
                    Email = "dagloriaedson257+marceneiro1@gmail.com",
                    Nome = "Alberto Rodrigues",
                    Localizacao = "Lisboa",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Marceneiro",
                    PrecoBase = 28m,
                    Bio = "Marceneiro artesanal. Criação de móveis sob medida, restauração de peças antigas e reparos em madeira.",
                    IsPremium = true
                },
                new {
                    Email = "dagloriaedson257+marceneiro2@gmail.com",
                    Nome = "Jorge Nunes",
                    Localizacao = "Porto",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Carpinteiro",
                    PrecoBase = 25m,
                    Bio = "Carpinteiro especializado em estruturas de madeira, telhados, assoalhos e esquadrias. Trabalho de alta qualidade.",
                    IsPremium = false
                },

                // SERRALHEIRO (2)
                new {
                    Email = "dagloriaedson257+serralheiro1@gmail.com",
                    Nome = "Luís Sousa",
                    Localizacao = "Lisboa",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Serralheiro",
                    PrecoBase = 30m,
                    Bio = "Serralheiro especializado em portões, grades, janelas de ferro e alumínio. Estruturas metálicas sob medida.",
                    IsPremium = true
                },
                new {
                    Email = "dagloriaedson257+serralheiro2@gmail.com",
                    Nome = "Paulo Castro",
                    Localizacao = "Porto",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Soldador",
                    PrecoBase = 32m,
                    Bio = "Soldador profissional TIG e MIG. Reparações metálicas, fabricação de peças e estruturas em metal.",
                    IsPremium = false
                },

                // JARDINEIRO (2)
                new {
                    Email = "dagloriaedson257+jardineiro1@gmail.com",
                    Nome = "Ricardo Gomes",
                    Localizacao = "Lisboa",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Jardineiro",
                    PrecoBase = 15m,
                    Bio = "Jardineiro para manutenção de jardins, cortes de relva, poda de árvores e arbustos, e plantio de flores.",
                    IsPremium = false
                },
                new {
                    Email = "dagloriaedson257+jardineiro2@gmail.com",
                    Nome = "Miguel Cardoso",
                    Localizacao = "Porto",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Paisagista",
                    PrecoBase = 25m,
                    Bio = "Paisagista para criação e reforma de jardins. Projetos paisagísticos residenciais e comerciais, escolha de plantas e irrigação.",
                    IsPremium = true
                },

                // LIMPEZA (2)
                new {
                    Email = "dagloriaedson257+limpeza1@gmail.com",
                    Nome = "Maria do Céu",
                    Localizacao = "Lisboa",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Serviços de Limpeza",
                    PrecoBase = 12m,
                    Bio = "Serviços de limpeza residencial e comercial. Limpeza geral, higienização e organização de espaços.",
                    IsPremium = false
                },
                new {
                    Email = "dagloriaedson257+limpeza2@gmail.com",
                    Nome = "Sandra Reis",
                    Localizacao = "Porto",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Limpeza Pós-Obra",
                    PrecoBase = 18m,
                    Bio = "Especialista em limpeza pós-obra e pós-construção. Remoção de resíduos, poeira e acabamentos para entrega de imóveis.",
                    IsPremium = true
                },

                // MUDANÇAS (2)
                new {
                    Email = "dagloriaedson257+mudancas1@gmail.com",
                    Nome = "Nuno Mendes",
                    Localizacao = "Lisboa",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Transportador",
                    PrecoBase = 25m,
                    Bio = "Serviços de mudanças residenciais e comerciais. Transporte de móveis, caixas e objetos com cuidado e segurança.",
                    IsPremium = false
                },
                new {
                    Email = "dagloriaedson257+mudancas2@gmail.com",
                    Nome = "Rui Santos",
                    Localizacao = "Porto",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Montador de Móveis",
                    PrecoBase = 20m,
                    Bio = "Montador profissional de móveis planejados e comum. Montagem de estantes, guarda-roupas, camas e móveis de escritório.",
                    IsPremium = true
                },

                // REPARAÇÕES (2)
                new {
                    Email = "dagloriaedson257+reparacoes1@gmail.com",
                    Nome = "David Lopes",
                    Localizacao = "Lisboa",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Técnico de Reparações",
                    PrecoBase = 22m,
                    Bio = "Faz-tudo para pequenas reparações domésticas. Troca de torneiras, fechaduras, tomadas, montagem e pequenos consertos.",
                    IsPremium = false
                },
                new {
                    Email = "dagloriaedson257+reparacoes2@gmail.com",
                    Nome = "Hélder Costa",
                    Localizacao = "Porto",
                    Categoria = "Trabalhos Manuais",
                    Especialidade = "Técnico de Eletrodomésticos",
                    PrecoBase = 30m,
                    Bio = "Reparação de eletrodomésticos em geral. Máquinas de lavar, frigoríficos, fogões, micro-ondas e secadores.",
                    IsPremium = true
                }
            };

            // Criar cada profissional
            foreach (var prof in professionals) {
                var user = await userManager.FindByEmailAsync(prof.Email);
                if (user == null) {
                    user = new ApplicationUser {
                        UserName = prof.Email,
                        Email = prof.Email,
                        Nome = prof.Nome,
                        Localizacao = prof.Localizacao,
                        Categoria = prof.Categoria,
                        Especialidade = prof.Especialidade,
                        PrecoBase = prof.PrecoBase,
                        Bio = prof.Bio,
                        IsPremium = prof.IsPremium,
                        IsActive = true,
                        EmailConfirmed = true,
                        DataRegistro = DateTime.UtcNow
                    };

                    var result = await userManager.CreateAsync(user, "Teste123!");
                    if (result.Succeeded) {
                        await userManager.AddToRoleAsync(user, "Professional");
                        await userManager.AddToRoleAsync(user, "Client");
                        Console.WriteLine($"✓ Profissional criado: {prof.Nome} - {prof.Email}");
                    } else {
                        Console.WriteLine($"✗ Erro ao criar {prof.Email}");
                        foreach (var error in result.Errors) {
                            Console.WriteLine($"  - {error.Description}");
                        }
                    }
                } else {
                    Console.WriteLine($"✓ Profissional já existe: {prof.Email}");
                }
            }

            // ============================================
            // 4. CRIAR CLIENTES (10 CLIENTES)
            // ============================================
            Console.WriteLine("Criando clientes...");

            var clients = new[]
            {
                new {
                    Email = "dagloriaedson257+cliente1@gmail.com",
                    Nome = "Isabel Nogueira",
                    Localizacao = "Lisboa",
                    Bio = "Proprietária de um hotel boutique, procura serviços de manutenção e reforma."
                },
                new {
                    Email = "dagloriaedson257+cliente2@gmail.com",
                    Nome = "Fernando Castro",
                    Localizacao = "Porto",
                    Bio = "Administrador de condomínio, precisa de profissionais para manutenção predial."
                },
                new {
                    Email = "dagloriaedson257+cliente3@gmail.com",
                    Nome = "Teresa Abreu",
                    Localizacao = "Coimbra",
                    Bio = "Arquiteta, busca parcerias com profissionais de construção e acabamento."
                },
                new {
                    Email = "dagloriaedson257+cliente4@gmail.com",
                    Nome = "Rui Machado",
                    Localizacao = "Braga",
                    Bio = "Dono de imobiliária, precisa de reformas em imóveis para venda."
                },
                new {
                    Email = "dagloriaedson257+cliente5@gmail.com",
                    Nome = "Sílvia Correia",
                    Localizacao = "Faro",
                    Bio = "Gestora de restaurantes, busca serviços de manutenção e reparos."
                },
                new {
                    Email = "dagloriaedson257+cliente6@gmail.com",
                    Nome = "Jorge Mendes",
                    Localizacao = "Lisboa",
                    Bio = "Proprietário de casa antiga, precisa de restauração e reparos."
                },
                new {
                    Email = "dagloriaedson257+cliente7@gmail.com",
                    Nome = "Lúcia Andrade",
                    Localizacao = "Porto",
                    Bio = "Dona de apartamento novo, precisa de pintura e acabamentos."
                },
                new {
                    Email = "dagloriaedson257+cliente8@gmail.com",
                    Nome = "Mário Brito",
                    Localizacao = "Coimbra",
                    Bio = "Empresário, construindo escritório e precisa de vários profissionais."
                },
                new {
                    Email = "dagloriaedson257+cliente9@gmail.com",
                    Nome = "Helena Vaz",
                    Localizacao = "Braga",
                    Bio = "Decora casa nova e precisa de pintores, eletricistas e marceneiros."
                },
                new {
                    Email = "dagloriaedson257+cliente10@gmail.com",
                    Nome = "Simão Ferreira",
                    Localizacao = "Faro",
                    Bio = "Gerente de resort, precisa de manutenção contínua e reformas."
                }
            };

            foreach (var client in clients) {
                var user = await userManager.FindByEmailAsync(client.Email);
                if (user == null) {
                    user = new ApplicationUser {
                        UserName = client.Email,
                        Email = client.Email,
                        Nome = client.Nome,
                        Localizacao = client.Localizacao,
                        Bio = client.Bio,
                        IsActive = true,
                        EmailConfirmed = true,
                        DataRegistro = DateTime.UtcNow
                    };

                    var result = await userManager.CreateAsync(user, "Teste123!");
                    if (result.Succeeded) {
                        await userManager.AddToRoleAsync(user, "Client");
                        Console.WriteLine($"✓ Cliente criado: {client.Nome} - {client.Email}");
                    } else {
                        Console.WriteLine($"✗ Erro ao criar {client.Email}");
                        foreach (var error in result.Errors) {
                            Console.WriteLine($"  - {error.Description}");
                        }
                    }
                } else {
                    Console.WriteLine($"✓ Cliente já existe: {client.Email}");
                }
            }

            // ============================================
            // 5. CRIAR SERVIÇOS PROFISSIONAIS (CATÁLOGO)
            // ============================================
            Console.WriteLine("Criando serviços profissionais...");

            if (!context.ServicosProfissionais.Any()) {
                var profissionais = await userManager.GetUsersInRoleAsync("Professional");

                if (profissionais.Any()) {
                    var servicosProfissionais = new List<ServicoProfissional>();

                    // Função para adicionar serviços de forma segura
                    void AdicionarServico(string email, string nome, string descricao, string categoria, decimal preco, string tempoEstimado) {
                        var profissional = profissionais.FirstOrDefault(u => u.Email == email);
                        if (profissional != null) {
                            servicosProfissionais.Add(new ServicoProfissional {
                                ProfissionalId = profissional.Id,
                                Nome = nome,
                                Descricao = descricao,
                                Categoria = categoria,
                                Preco = preco,
                                TempoEstimado = tempoEstimado,
                                IsAtivo = true,
                                DataCriacao = DateTime.UtcNow
                            });
                        }
                    }

                    // ===== PROFISSÕES DIGITAIS =====

                    // Tecnologia
                    AdicionarServico("dagloriaedson257+tecnologia1@gmail.com", "Desenvolvimento de Websites", "Criação de websites institucionais, blogs e land pages responsivos.", "Tecnologia", 1500, "2-3 semanas");
                    AdicionarServico("dagloriaedson257+tecnologia1@gmail.com", "Desenvolvimento de E-commerce", "Lojas online completas com carrinho, pagamentos e gestão de produtos.", "Tecnologia", 3000, "4-6 semanas");
                    AdicionarServico("dagloriaedson257+tecnologia2@gmail.com", "Desenvolvimento de Apps Android", "Aplicativos nativos para Android com Kotlin/Java.", "Tecnologia", 3500, "4-8 semanas");
                    AdicionarServico("dagloriaedson257+tecnologia2@gmail.com", "Desenvolvimento de Apps iOS", "Aplicativos nativos para iOS com Swift.", "Tecnologia", 4000, "4-8 semanas");
                    AdicionarServico("dagloriaedson257+tecnologia3@gmail.com", "Desenvolvimento de APIs", "Criação de APIs RESTful e microsserviços.", "Tecnologia", 2000, "2-4 semanas");
                    AdicionarServico("dagloriaedson257+tecnologia4@gmail.com", "Migração para Cloud", "Migração de infraestrutura para AWS/Azure/Google Cloud.", "Tecnologia", 5000, "4-6 semanas");

                    // Design
                    AdicionarServico("dagloriaedson257+design1@gmail.com", "Design de UI/UX para Websites", "Criação de interfaces modernas e experiencia do usuário para websites.", "Design", 1800, "2-3 semanas");
                    AdicionarServico("dagloriaedson257+design1@gmail.com", "Design de UI/UX para Apps", "Design de interfaces para aplicativos mobile com foco em usabilidade.", "Design", 2200, "3-4 semanas");
                    AdicionarServico("dagloriaedson257+design2@gmail.com", "Criação de Logotipos", "Design de logotipos profissionais e identidade visual.", "Design", 500, "1 semana");
                    AdicionarServico("dagloriaedson257+design2@gmail.com", "Design de Materiais Gráficos", "Cartões, panfletos, banners e materiais para impressão.", "Design", 300, "3-5 dias");
                    AdicionarServico("dagloriaedson257+design3@gmail.com", "Motion Graphics", "Animações e vinhetas para vídeos e redes sociais.", "Design", 800, "1-2 semanas");
                    AdicionarServico("dagloriaedson257+design4@gmail.com", "Design de Embalagens", "Criação de embalagens personalizadas para produtos.", "Design", 1200, "2-3 semanas");

                    // Marketing
                    AdicionarServico("dagloriaedson257+marketing1@gmail.com", "Consultoria SEO", "Otimização para mecanismos de busca e melhoria de posicionamento.", "Marketing", 1000, "1 mês");
                    AdicionarServico("dagloriaedson257+marketing1@gmail.com", "Gestão de Google Ads", "Criação e gestão de campanhas no Google Ads.", "Marketing", 800, "Mensal");
                    AdicionarServico("dagloriaedson257+marketing2@gmail.com", "Gestão de Redes Sociais", "Gestão completa de Instagram, Facebook e LinkedIn.", "Marketing", 600, "Mensal");
                    AdicionarServico("dagloriaedson257+marketing2@gmail.com", "Criação de Conteúdo", "Posts, stories e artes para redes sociais.", "Marketing", 400, "Semanal");
                    AdicionarServico("dagloriaedson257+marketing3@gmail.com", "Campanhas de Email Marketing", "Criação e automação de campanhas de email.", "Marketing", 700, "Por campanha");
                    AdicionarServico("dagloriaedson257+marketing4@gmail.com", "Estratégias de Growth", "Estratégias para crescimento acelerado de startups.", "Marketing", 2000, "Por projeto");

                    // Arquitetura
                    AdicionarServico("dagloriaedson257+arquitetura1@gmail.com", "Projetos Residenciais", "Projetos arquitetônicos para casas e apartamentos.", "Arquitetura", 4000, "4-6 semanas");
                    AdicionarServico("dagloriaedson257+arquitetura2@gmail.com", "Design de Interiores", "Projetos de decoração e otimização de espaços internos.", "Arquitetura", 2500, "3-4 semanas");
                    AdicionarServico("dagloriaedson257+arquitetura3@gmail.com", "Projetos Paisagísticos", "Criação de jardins e áreas verdes.", "Arquitetura", 3000, "3-5 semanas");
                    AdicionarServico("dagloriaedson257+arquitetura4@gmail.com", "Consultoria de Decoração", "Consultoria pontual para escolha de móveis e cores.", "Arquitetura", 500, "1 semana");

                    // Consultoria
                    AdicionarServico("dagloriaedson257+consultoria1@gmail.com", "Planejamento Estratégico", "Desenvolvimento de planejamento estratégico para empresas.", "Consultoria", 3000, "3-4 semanas");
                    AdicionarServico("dagloriaedson257+consultoria2@gmail.com", "Planejamento Financeiro", "Planejamento financeiro pessoal e empresarial.", "Consultoria", 1500, "2 semanas");
                    AdicionarServico("dagloriaedson257+consultoria3@gmail.com", "Recrutamento e Seleção", "Processos de recrutamento e seleção de talentos.", "Consultoria", 2000, "Por processo");
                    AdicionarServico("dagloriaedson257+consultoria4@gmail.com", "Estratégias de Marketing", "Desenvolvimento de estratégias de marketing.", "Consultoria", 2500, "3-4 semanas");

                    // Fotografia
                    AdicionarServico("dagloriaedson257+fotografia1@gmail.com", "Fotografia de Eventos", "Cobertura fotográfica de casamentos, aniversários e eventos.", "Fotografia", 800, "1 dia");
                    AdicionarServico("dagloriaedson257+fotografia1@gmail.com", "Ensaios Fotográficos", "Ensaios externos ou em estúdio para famílias, casais e profissionais.", "Fotografia", 350, "2 horas");
                    AdicionarServico("dagloriaedson257+fotografia2@gmail.com", "Produção de Vídeos", "Vídeos institucionais e comerciais.", "Fotografia", 2000, "2-3 semanas");
                    AdicionarServico("dagloriaedson257+fotografia3@gmail.com", "Fotografia de Produto", "Fotos para e-commerce e catálogos.", "Fotografia", 400, "Por sessão");
                    AdicionarServico("dagloriaedson257+fotografia4@gmail.com", "Edição de Fotos", "Tratamento e edição profissional de imagens.", "Fotografia", 50, "Por foto");

                    // ===== TRABALHOS MANUAIS =====

                    // Pintor
                    AdicionarServico("dagloriaedson257+pintor1@gmail.com", "Pintura de Interiores", "Pintura de paredes, tetos e rodapés em ambientes internos.", "Trabalhos Manuais", 200, "Por cômodo");
                    AdicionarServico("dagloriaedson257+pintor1@gmail.com", "Pintura de Exteriores", "Pintura de fachadas, muros e áreas externas.", "Trabalhos Manuais", 350, "Por fachada");
                    AdicionarServico("dagloriaedson257+pintor2@gmail.com", "Textura e Efeitos Decorativos", "Aplicação de texturas e efeitos decorativos.", "Trabalhos Manuais", 250, "Por parede");
                    AdicionarServico("dagloriaedson257+pintor2@gmail.com", "Pintura de Obras Comerciais", "Pintura de lojas e escritórios.", "Trabalhos Manuais", 500, "Por projeto");

                    // Canalizador
                    AdicionarServico("dagloriaedson257+canalizador1@gmail.com", "Reparação de Torneiras", "Troca e reparação de torneiras e válvulas.", "Trabalhos Manuais", 50, "1-2 horas");
                    AdicionarServico("dagloriaedson257+canalizador1@gmail.com", "Instalação de Canalizações", "Instalação completa de canalizações.", "Trabalhos Manuais", 400, "1-2 dias");
                    AdicionarServico("dagloriaedson257+canalizador2@gmail.com", "Detecção de Fugas", "Detecção eletrônica de fugas de água.", "Trabalhos Manuais", 100, "2-4 horas");
                    AdicionarServico("dagloriaedson257+canalizador2@gmail.com", "Desentupimentos", "Desentupimento de pias, ralos e esgotos.", "Trabalhos Manuais", 70, "1-2 horas");

                    // Eletricista
                    AdicionarServico("dagloriaedson257+eletricista1@gmail.com", "Instalação Elétrica Residencial", "Instalação completa de fiação e quadros.", "Trabalhos Manuais", 500, "2-3 dias");
                    AdicionarServico("dagloriaedson257+eletricista1@gmail.com", "Reparos Elétricos", "Reparação de curto-circuitos e troca de tomadas.", "Trabalhos Manuais", 45, "1-2 horas");
                    AdicionarServico("dagloriaedson257+eletricista2@gmail.com", "Instalação Industrial", "Instalação elétrica para indústrias.", "Trabalhos Manuais", 800, "Por projeto");
                    AdicionarServico("dagloriaedson257+eletricista2@gmail.com", "Manutenção de Máquinas", "Manutenção elétrica de máquinas industriais.", "Trabalhos Manuais", 60, "Por hora");

                    // Pedreiro
                    AdicionarServico("dagloriaedson257+pedreiro1@gmail.com", "Construção de Paredes", "Assentamento de tijolos e blocos.", "Trabalhos Manuais", 180, "Por m²");
                    AdicionarServico("dagloriaedson257+pedreiro1@gmail.com", "Reboco e Chapisco", "Aplicação de reboco em paredes.", "Trabalhos Manuais", 120, "Por m²");
                    AdicionarServico("dagloriaedson257+pedreiro2@gmail.com", "Assentamento de Azulejos", "Assentamento de azulejos e porcelanatos.", "Trabalhos Manuais", 150, "Por m²");
                    AdicionarServico("dagloriaedson257+pedreiro2@gmail.com", "Contrapiso", "Preparação de contrapiso para revestimentos.", "Trabalhos Manuais", 100, "Por m²");

                    // Marceneiro
                    AdicionarServico("dagloriaedson257+marceneiro1@gmail.com", "Móveis Sob Medida", "Criação de móveis planejados sob medida.", "Trabalhos Manuais", 1000, "Por projeto");
                    AdicionarServico("dagloriaedson257+marceneiro1@gmail.com", "Restauração de Móveis", "Restauração de móveis antigos.", "Trabalhos Manuais", 200, "Por peça");
                    AdicionarServico("dagloriaedson257+marceneiro2@gmail.com", "Estruturas de Madeira", "Construção de telhados e assoalhos.", "Trabalhos Manuais", 300, "Por m²");
                    AdicionarServico("dagloriaedson257+marceneiro2@gmail.com", "Portas e Janelas", "Fabricação de portas e janelas de madeira.", "Trabalhos Manuais", 400, "Por unidade");

                    // Serralheiro
                    AdicionarServico("dagloriaedson257+serralheiro1@gmail.com", "Portões e Grades", "Fabricação de portões e grades de ferro.", "Trabalhos Manuais", 500, "Por projeto");
                    AdicionarServico("dagloriaedson257+serralheiro1@gmail.com", "Estruturas Metálicas", "Fabricação de estruturas metálicas.", "Trabalhos Manuais", 600, "Por projeto");
                    AdicionarServico("dagloriaedson257+serralheiro2@gmail.com", "Soldas e Reparos", "Serviços de solda para reparos.", "Trabalhos Manuais", 45, "Por hora");
                    AdicionarServico("dagloriaedson257+serralheiro2@gmail.com", "Peças Sob Medida", "Fabricação de peças metálicas sob medida.", "Trabalhos Manuais", 80, "Por peça");

                    // Jardineiro
                    AdicionarServico("dagloriaedson257+jardineiro1@gmail.com", "Manutenção de Jardins", "Corte de relva e poda de arbustos.", "Trabalhos Manuais", 100, "Por visita");
                    AdicionarServico("dagloriaedson257+jardineiro1@gmail.com", "Plantio e Transplante", "Plantio de flores e árvores.", "Trabalhos Manuais", 80, "Por hora");
                    AdicionarServico("dagloriaedson257+jardineiro2@gmail.com", "Projetos Paisagísticos", "Criação de projetos de paisagismo.", "Trabalhos Manuais", 500, "Por projeto");
                    AdicionarServico("dagloriaedson257+jardineiro2@gmail.com", "Sistemas de Irrigação", "Instalação de sistemas de irrigação.", "Trabalhos Manuais", 300, "Por projeto");

                    // Limpeza
                    AdicionarServico("dagloriaedson257+limpeza1@gmail.com", "Limpeza Residencial", "Limpeza geral de casas e apartamentos.", "Trabalhos Manuais", 80, "Por visita");
                    AdicionarServico("dagloriaedson257+limpeza1@gmail.com", "Limpeza Comercial", "Limpeza de escritórios e lojas.", "Trabalhos Manuais", 120, "Por visita");
                    AdicionarServico("dagloriaedson257+limpeza2@gmail.com", "Limpeza Pós-Obra", "Limpeza após reformas e construções.", "Trabalhos Manuais", 200, "Por projeto");
                    AdicionarServico("dagloriaedson257+limpeza2@gmail.com", "Higienização de Estofados", "Limpeza profunda de sofás e colchões.", "Trabalhos Manuais", 150, "Por peça");

                    // Mudanças
                    AdicionarServico("dagloriaedson257+mudancas1@gmail.com", "Mudanças Residenciais", "Transporte de móveis e caixas.", "Trabalhos Manuais", 300, "Por mudança");
                    AdicionarServico("dagloriaedson257+mudancas1@gmail.com", "Mudanças Comerciais", "Mudança de escritórios e empresas.", "Trabalhos Manuais", 500, "Por mudança");
                    AdicionarServico("dagloriaedson257+mudancas2@gmail.com", "Montagem de Móveis", "Montagem de móveis planejados.", "Trabalhos Manuais", 100, "Por peça");
                    AdicionarServico("dagloriaedson257+mudancas2@gmail.com", "Embalagem de Objetos", "Serviço de embalagem para mudanças.", "Trabalhos Manuais", 80, "Por hora");

                    // Reparações
                    AdicionarServico("dagloriaedson257+reparacoes1@gmail.com", "Pequenas Reparações", "Troca de torneiras, fechaduras e tomadas.", "Trabalhos Manuais", 50, "Por serviço");
                    AdicionarServico("dagloriaedson257+reparacoes1@gmail.com", "Reparações Domésticas", "Pequenos consertos em geral.", "Trabalhos Manuais", 45, "Por hora");
                    AdicionarServico("dagloriaedson257+reparacoes2@gmail.com", "Reparação de Eletrodomésticos", "Conserto de máquinas de lavar, frigoríficos, etc.", "Trabalhos Manuais", 60, "Por reparo");
                    AdicionarServico("dagloriaedson257+reparacoes2@gmail.com", "Manutenção de Ar Condicionado", "Limpeza e reparação de AC.", "Trabalhos Manuais", 80, "Por serviço");

                    // Adicionar todos os serviços ao contexto
                    foreach (var servico in servicosProfissionais) {
                        context.ServicosProfissionais.Add(servico);
                    }

                    await context.SaveChangesAsync();
                    Console.WriteLine($"✓ {servicosProfissionais.Count} serviços profissionais criados");

                    // Mostrar categorias criadas
                    var categoriasCriadas = servicosProfissionais
                        .Select(s => s.Categoria)
                        .Distinct()
                        .ToList();
                    Console.WriteLine($"  Categorias: {string.Join(", ", categoriasCriadas)}");
                }
            } else {
                Console.WriteLine("✓ Serviços profissionais já existem");
            }

            // ============================================
            // 6. CRIAR SERVIÇOS CONTRATADOS
            // ============================================
            Console.WriteLine("Criando serviços contratados...");

            if (!context.Servicos.Any()) {
                var clientes = await userManager.GetUsersInRoleAsync("Client");
                var profissionais = await userManager.GetUsersInRoleAsync("Professional");

                if (clientes.Count >= 5 && profissionais.Count >= 10) {
                    var servicosContratados = new List<Servico>();

                    // Cliente 1 contrata Pintor
                    var cliente1 = clientes.FirstOrDefault(u => u.Email == "dagloriaedson257+cliente1@gmail.com");
                    var pintor1 = profissionais.FirstOrDefault(u => u.Email == "dagloriaedson257+pintor1@gmail.com");
                    if (cliente1 != null && pintor1 != null) {
                        servicosContratados.Add(new Servico {
                            ClienteId = cliente1.Id,
                            ProfissionalId = pintor1.Id,
                            Titulo = "Pintura de Hotel Boutique",
                            Descricao = "Preciso pintar 10 quartos e áreas comuns do hotel. Tinta de qualidade e acabamento profissional.",
                            Categoria = "Trabalhos Manuais",
                            Localizacao = "Lisboa",
                            PrecoAcordado = 2500,
                            Estado = EstadoServico.EmProgresso,
                            DataSolicitacao = DateTime.UtcNow.AddDays(-15),
                            DataAceitacao = DateTime.UtcNow.AddDays(-14),
                            DataInicio = DateTime.UtcNow.AddDays(-10)
                        });
                    }

                    // Cliente 2 contrata Canalizador
                    var cliente2 = clientes.FirstOrDefault(u => u.Email == "dagloriaedson257+cliente2@gmail.com");
                    var canalizador1 = profissionais.FirstOrDefault(u => u.Email == "dagloriaedson257+canalizador1@gmail.com");
                    if (cliente2 != null && canalizador1 != null) {
                        servicosContratados.Add(new Servico {
                            ClienteId = cliente2.Id,
                            ProfissionalId = canalizador1.Id,
                            Titulo = "Reparação de Fugas em Condomínio",
                            Descricao = "Fugas de água em várias áreas do condomínio. Precisa detectar e reparar.",
                            Categoria = "Trabalhos Manuais",
                            Localizacao = "Porto",
                            PrecoAcordado = 800,
                            Estado = EstadoServico.Pendente,
                            DataSolicitacao = DateTime.UtcNow.AddDays(-3)
                        });
                    }

                    // Cliente 3 contrata Eletricista
                    var cliente3 = clientes.FirstOrDefault(u => u.Email == "dagloriaedson257+cliente3@gmail.com");
                    var eletricista1 = profissionais.FirstOrDefault(u => u.Email == "dagloriaedson257+eletricista1@gmail.com");
                    if (cliente3 != null && eletricista1 != null) {
                        servicosContratados.Add(new Servico {
                            ClienteId = cliente3.Id,
                            ProfissionalId = eletricista1.Id,
                            Titulo = "Instalação Elétrica para Escritório",
                            Descricao = "Preciso de instalação elétrica completa para novo escritório de arquitetura.",
                            Categoria = "Trabalhos Manuais",
                            Localizacao = "Coimbra",
                            PrecoAcordado = 1500,
                            Estado = EstadoServico.Aceite,
                            DataSolicitacao = DateTime.UtcNow.AddDays(-8),
                            DataAceitacao = DateTime.UtcNow.AddDays(-7)
                        });
                    }

                    // Cliente 4 contrata Pedreiro
                    var cliente4 = clientes.FirstOrDefault(u => u.Email == "dagloriaedson257+cliente4@gmail.com");
                    var pedreiro1 = profissionais.FirstOrDefault(u => u.Email == "dagloriaedson257+pedreiro1@gmail.com");
                    if (cliente4 != null && pedreiro1 != null) {
                        servicosContratados.Add(new Servico {
                            ClienteId = cliente4.Id,
                            ProfissionalId = pedreiro1.Id,
                            Titulo = "Reforma de Apartamento para Venda",
                            Descricao = "Preciso de pedreiro para pequenas reformas em 3 apartamentos antes de vender.",
                            Categoria = "Trabalhos Manuais",
                            Localizacao = "Braga",
                            PrecoAcordado = 2000,
                            Estado = EstadoServico.Concluido,
                            DataSolicitacao = DateTime.UtcNow.AddDays(-45),
                            DataAceitacao = DateTime.UtcNow.AddDays(-44),
                            DataInicio = DateTime.UtcNow.AddDays(-43),
                            DataConclusaoProfissional = DateTime.UtcNow.AddDays(-10),
                            DataConfirmacaoCliente = DateTime.UtcNow.AddDays(-8),
                            DataConclusaoFinal = DateTime.UtcNow.AddDays(-7)
                        });
                    }

                    // Cliente 5 contrata Marceneiro
                    var cliente5 = clientes.FirstOrDefault(u => u.Email == "dagloriaedson257+cliente5@gmail.com");
                    var marceneiro1 = profissionais.FirstOrDefault(u => u.Email == "dagloriaedson257+marceneiro1@gmail.com");
                    if (cliente5 != null && marceneiro1 != null) {
                        servicosContratados.Add(new Servico {
                            ClienteId = cliente5.Id,
                            ProfissionalId = marceneiro1.Id,
                            Titulo = "Móveis Planejados para Restaurante",
                            Descricao = "Preciso de balcão, estantes e móveis planejados para novo restaurante.",
                            Categoria = "Trabalhos Manuais",
                            Localizacao = "Faro",
                            PrecoAcordado = 3500,
                            Estado = EstadoServico.EmProgresso,
                            DataSolicitacao = DateTime.UtcNow.AddDays(-20),
                            DataAceitacao = DateTime.UtcNow.AddDays(-19),
                            DataInicio = DateTime.UtcNow.AddDays(-15)
                        });
                    }

                    // Cliente 6 contrata Serralheiro
                    var cliente6 = clientes.FirstOrDefault(u => u.Email == "dagloriaedson257+cliente6@gmail.com");
                    var serralheiro1 = profissionais.FirstOrDefault(u => u.Email == "dagloriaedson257+serralheiro1@gmail.com");
                    if (cliente6 != null && serralheiro1 != null) {
                        servicosContratados.Add(new Servico {
                            ClienteId = cliente6.Id,
                            ProfissionalId = serralheiro1.Id,
                            Titulo = "Portão de Ferro para Casa Antiga",
                            Descricao = "Preciso de portão de ferro sob medida para casa antiga, estilo clássico.",
                            Categoria = "Trabalhos Manuais",
                            Localizacao = "Lisboa",
                            PrecoAcordado = 1200,
                            Estado = EstadoServico.Aceite,
                            DataSolicitacao = DateTime.UtcNow.AddDays(-12),
                            DataAceitacao = DateTime.UtcNow.AddDays(-10)
                        });
                    }

                    // Cliente 7 contrata Jardineiro
                    var cliente7 = clientes.FirstOrDefault(u => u.Email == "dagloriaedson257+cliente7@gmail.com");
                    var jardineiro1 = profissionais.FirstOrDefault(u => u.Email == "dagloriaedson257+jardineiro1@gmail.com");
                    if (cliente7 != null && jardineiro1 != null) {
                        servicosContratados.Add(new Servico {
                            ClienteId = cliente7.Id,
                            ProfissionalId = jardineiro1.Id,
                            Titulo = "Manutenção de Jardim",
                            Descricao = "Manutenção mensal do jardim do apartamento.",
                            Categoria = "Trabalhos Manuais",
                            Localizacao = "Porto",
                            PrecoAcordado = 100,
                            Estado = EstadoServico.EmProgresso,
                            DataSolicitacao = DateTime.UtcNow.AddDays(-60),
                            DataAceitacao = DateTime.UtcNow.AddDays(-58),
                            DataInicio = DateTime.UtcNow.AddDays(-55)
                        });
                    }

                    // Cliente 8 contrata Desenvolvedor
                    var cliente8 = clientes.FirstOrDefault(u => u.Email == "dagloriaedson257+cliente8@gmail.com");
                    var tecnologia1 = profissionais.FirstOrDefault(u => u.Email == "dagloriaedson257+tecnologia1@gmail.com");
                    if (cliente8 != null && tecnologia1 != null) {
                        servicosContratados.Add(new Servico {
                            ClienteId = cliente8.Id,
                            ProfissionalId = tecnologia1.Id,
                            Titulo = "Desenvolvimento de Site para Empresa",
                            Descricao = "Preciso de site institucional para minha construtora.",
                            Categoria = "Tecnologia",
                            Localizacao = "Coimbra",
                            PrecoAcordado = 1800,
                            Estado = EstadoServico.Pendente,
                            DataSolicitacao = DateTime.UtcNow.AddDays(-2)
                        });
                    }

                    // Cliente 9 contrata Designer
                    var cliente9 = clientes.FirstOrDefault(u => u.Email == "dagloriaedson257+cliente9@gmail.com");
                    var design1 = profissionais.FirstOrDefault(u => u.Email == "dagloriaedson257+design1@gmail.com");
                    if (cliente9 != null && design1 != null) {
                        servicosContratados.Add(new Servico {
                            ClienteId = cliente9.Id,
                            ProfissionalId = design1.Id,
                            Titulo = "Design de Logotipo e Identidade Visual",
                            Descricao = "Preciso de logotipo e identidade visual para nova marca.",
                            Categoria = "Design",
                            Localizacao = "Braga",
                            PrecoAcordado = 800,
                            Estado = EstadoServico.Pendente,
                            DataSolicitacao = DateTime.UtcNow.AddDays(-1)
                        });
                    }

                    // Cliente 10 contrata Fotógrafo
                    var cliente10 = clientes.FirstOrDefault(u => u.Email == "dagloriaedson257+cliente10@gmail.com");
                    var fotografia1 = profissionais.FirstOrDefault(u => u.Email == "dagloriaedson257+fotografia1@gmail.com");
                    if (cliente10 != null && fotografia1 != null) {
                        servicosContratados.Add(new Servico {
                            ClienteId = cliente10.Id,
                            ProfissionalId = fotografia1.Id,
                            Titulo = "Ensaio Fotográfico para Resort",
                            Descricao = "Preciso de fotos profissionais para divulgação do resort.",
                            Categoria = "Fotografia",
                            Localizacao = "Faro",
                            PrecoAcordado = 600,
                            Estado = EstadoServico.Aceite,
                            DataSolicitacao = DateTime.UtcNow.AddDays(-5),
                            DataAceitacao = DateTime.UtcNow.AddDays(-4)
                        });
                    }

                    if (servicosContratados.Any()) {
                        context.Servicos.AddRange(servicosContratados);
                        await context.SaveChangesAsync();
                        Console.WriteLine($"✓ {servicosContratados.Count} serviços contratados criados");
                    }
                } else {
                    Console.WriteLine("✗ Não há usuários suficientes para criar serviços");
                }
            } else {
                Console.WriteLine("✓ Serviços já existem");
            }

            // ============================================
            // 7. CRIAR AVALIAÇÕES
            // ============================================
            Console.WriteLine("Criando avaliações...");

            if (!context.Avaliacoes.Any()) {
                var servicosConcluidos = context.Servicos
                    .Where(s => s.Estado == EstadoServico.Concluido)
                    .ToList();

                if (servicosConcluidos.Any()) {
                    var random = new Random();
                    var avaliacoes = servicosConcluidos.Select(s => new Avaliacao {
                        ServicoId = s.Id,
                        AvaliadorId = s.ClienteId,
                        AvaliadoId = s.ProfissionalId,
                        Nota = random.Next(4, 6),
                        Comentario = random.Next(0, 10) > 3 ?
                            "Excelente trabalho! Profissional muito competente e pontual." :
                            "Bom trabalho, recomendo!",
                        DataAvaliacao = DateTime.UtcNow.AddDays(-random.Next(1, 15))
                    }).ToList();

                    context.Avaliacoes.AddRange(avaliacoes);
                    await context.SaveChangesAsync();
                    Console.WriteLine($"✓ {avaliacoes.Count} avaliações criadas");
                }
            } else {
                Console.WriteLine("✓ Avaliações já existem");
            }

            // ============================================
            // 8. CRIAR MENSAGENS
            // ============================================
            Console.WriteLine("Criando mensagens...");

            if (!context.Mensagens.Any()) {
                var users = context.Users.Take(8).ToList();
                if (users.Count >= 4) {
                    var mensagens = new[]
                    {
                        new Mensagem
                        {
                            RemetenteId = users[1].Id,
                            DestinatarioId = users[2].Id,
                            Texto = "Olá! Gostei do seu perfil. Precisa de um pintor para um hotel em Lisboa?",
                            DataEnvio = DateTime.UtcNow.AddHours(-48),
                            IsLida = true
                        },
                        new Mensagem
                        {
                            RemetenteId = users[2].Id,
                            DestinatarioId = users[1].Id,
                            Texto = "Sim, tenho disponibilidade a partir da próxima semana. Podemos marcar uma visita?",
                            DataEnvio = DateTime.UtcNow.AddHours(-47),
                            IsLida = true
                        },
                        new Mensagem
                        {
                            RemetenteId = users[3].Id,
                            DestinatarioId = users[4].Id,
                            Texto = "Preciso de um eletricista com urgência. Tem disponibilidade hoje?",
                            DataEnvio = DateTime.UtcNow.AddHours(-24),
                            IsLida = false
                        },
                        new Mensagem
                        {
                            RemetenteId = users[5].Id,
                            DestinatarioId = users[6].Id,
                            Texto = "Seu trabalho como marceneiro é incrível! Você faz móveis planejados?",
                            DataEnvio = DateTime.UtcNow.AddHours(-12),
                            IsLida = false
                        }
                    };

                    context.Mensagens.AddRange(mensagens);
                    await context.SaveChangesAsync();
                    Console.WriteLine($"✓ {mensagens.Length} mensagens criadas");
                }
            } else {
                Console.WriteLine("✓ Mensagens já existem");
            }

            // ============================================
            // 9. CRIAR FAVORITOS
            // ============================================
            Console.WriteLine("Criando favoritos...");

            if (!context.Favoritos.Any()) {
                var clientes = await userManager.GetUsersInRoleAsync("Client");
                var profissionais = await userManager.GetUsersInRoleAsync("Professional");

                if (clientes.Any() && profissionais.Any()) {
                    var random = new Random();
                    var favoritos = new List<Favorito>();

                    foreach (var cliente in clientes.Take(5)) {
                        var profissionaisAleatorios = profissionais
                            .OrderBy(x => random.Next())
                            .Take(random.Next(2, 5))
                            .ToList();

                        foreach (var prof in profissionaisAleatorios) {
                            favoritos.Add(new Favorito {
                                ClienteId = cliente.Id,
                                ProfissionalId = prof.Id,
                                DataAdicao = DateTime.UtcNow.AddDays(-random.Next(5, 30))
                            });
                        }
                    }

                    context.Favoritos.AddRange(favoritos);
                    await context.SaveChangesAsync();
                    Console.WriteLine($"✓ {favoritos.Count} favoritos criados");
                }
            } else {
                Console.WriteLine("✓ Favoritos já existem");
            }

            // ============================================
            // FINALIZAÇÃO
            // ============================================

            var totalUsers = await context.Users.CountAsync();
            var totalServices = await context.Servicos.CountAsync();
            var totalMessages = await context.Mensagens.CountAsync();
            var totalServicosProfissionais = await context.ServicosProfissionais.CountAsync();
            var totalAvaliacoes = await context.Avaliacoes.CountAsync();
            var totalFavoritos = await context.Favoritos.CountAsync();

            Console.WriteLine("=== SEED DATA FINALIZADO ===");
            Console.WriteLine($"Total Usuários: {totalUsers}");
            Console.WriteLine($"Total Serviços Contratados: {totalServices}");
            Console.WriteLine($"Total Serviços em Catálogo: {totalServicosProfissionais}");
            Console.WriteLine($"Total Avaliações: {totalAvaliacoes}");
            Console.WriteLine($"Total Mensagens: {totalMessages}");
            Console.WriteLine($"Total Favoritos: {totalFavoritos}");
            Console.WriteLine("=============================");
        }
    }
}