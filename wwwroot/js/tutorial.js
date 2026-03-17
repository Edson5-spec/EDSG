// tutorial.js - Versão simplificada e robusta
(function () {
    'use strict';

    console.log('📚 Tutorial.js carregado');

    class TutorialManager {
        constructor() {
            this.steps = [
                {
                    title: "🎉 Bem-vindo à EDSG!",
                    content: "Estamos muito felizes por ter-te connosco! Vamos conhecer as principais funcionalidades.",
                    icon: "bi-emoji-smile"
                },
                {
                    title: "🔍 Procurar Profissionais",
                    content: "Utiliza a barra de pesquisa ou os filtros para encontrar profissionais perto de ti.",
                    icon: "bi-search",
                    features: ["Mais de 40 categorias", "Filtros avançados", "Resultados em tempo real"]
                },
                {
                    title: "📋 Ver Perfis Detalhados",
                    content: "Cada profissional tem um perfil completo com portfólio, avaliações e informações.",
                    icon: "bi-person-badge",
                    features: ["Portfólio com imagens", "Avaliações reais", "Preços por hora"]
                },
                {
                    title: "💬 Conversar e Negociar",
                    content: "Troca mensagens diretamente com os profissionais para acertar detalhes.",
                    icon: "bi-chat-dots",
                    features: ["Chat em tempo real", "Notificações", "Histórico guardado"]
                },
                {
                    title: "📝 Solicitar Serviços",
                    content: "Quando encontrares o profissional ideal, podes solicitar um serviço diretamente.",
                    icon: "bi-file-earmark-text",
                    features: ["Acompanhamento", "Notificações", "Avaliação"]
                },
                {
                    title: "⭐ Tornar-se Premium",
                    content: "Destaque-se com o plano Premium e tenha benefícios exclusivos.",
                    icon: "bi-star",
                    features: ["Destaque nas buscas", "Selo verificado", "Suporte prioritário"]
                }
            ];

            this.currentStep = 0;
            this.isVisible = false;
            this.hasSeenTutorial = localStorage.getItem('edsg_tutorial_completed') === 'true';

            console.log('✅ TutorialManager criado');
            console.log('📊 hasSeenTutorial:', this.hasSeenTutorial);
        }

        init() {
            console.log('🔄 Iniciando TutorialManager...');

            // Verificar se é novo utilizador
            const isNewUser = this.checkIfNewUser();
            console.log('👤 isNewUser:', isNewUser);

            if (isNewUser && !this.hasSeenTutorial) {
                console.log('🎯 Novo utilizador detectado! Vai mostrar tutorial em 1 segundo...');
                setTimeout(() => {
                    this.show();
                }, 1000);
            } else {
                console.log('⏭️ Utilizador já viu tutorial ou não é novo');
            }

            // Adicionar botão de ajuda
            this.addHelpButton();
        }

        checkIfNewUser() {
            // Verificar URL
            const urlParams = new URLSearchParams(window.location.search);
            if (urlParams.get('newuser') === 'true') {
                console.log('📌 newuser=true na URL');
                return true;
            }

            // Verificar sessionStorage
            if (sessionStorage.getItem('just_registered') === 'true') {
                console.log('📌 just_registered no sessionStorage');
                return true;
            }

            // Verificar referrer (se veio da página de registro)
            if (document.referrer.includes('/Account/Register') ||
                document.referrer.includes('/Account/ExternalLogin')) {
                console.log('📌 Veio da página de registro');
                sessionStorage.setItem('just_registered', 'true');
                return true;
            }

            // Verificar se acabou de fazer login (opcional)
            const justLoggedIn = sessionStorage.getItem('just_logged_in');
            if (justLoggedIn === 'true') {
                console.log('📌 just_logged_in no sessionStorage');
                sessionStorage.removeItem('just_logged_in');
                return true;
            }

            return false;
        }

        show() {
            console.log('🎬 A mostrar tutorial');

            if (this.isVisible) {
                console.log('⚠️ Tutorial já está visível');
                return;
            }

            this.isVisible = true;
            this.createModal();
            this.showStep(0);
        }

        createModal() {
            // Remover modal existente
            const existingModal = document.getElementById('tutorialModal');
            if (existingModal) {
                existingModal.remove();
            }

            // Criar overlay
            const overlay = document.createElement('div');
            overlay.className = 'tutorial-overlay';
            overlay.id = 'tutorialOverlay';
            overlay.onclick = () => this.hide();

            // Criar container
            const container = document.createElement('div');
            container.className = 'tutorial-container';
            container.id = 'tutorialContainer';
            container.onclick = (e) => e.stopPropagation();

            // Criar dots de progresso
            let progressDots = '';
            for (let i = 0; i < this.steps.length; i++) {
                progressDots += `<div class="tutorial-progress-dot" onclick="window.tutorial.goToStep(${i})"></div>`;
            }

            // Criar steps
            let stepsHtml = '';
            this.steps.forEach((step, index) => {
                stepsHtml += `
                    <div class="tutorial-step" id="step-${index}">
                        <div class="tutorial-icon">
                            <i class="bi ${step.icon}"></i>
                        </div>
                        <h3 class="tutorial-step-title">${step.title}</h3>
                        <p class="tutorial-step-content">${step.content}</p>
                        ${step.features ? `
                            <div class="tutorial-features">
                                ${step.features.map(f => `
                                    <span class="tutorial-feature-badge">
                                        <i class="bi bi-check-circle"></i>
                                        <span class="feature-text">${f}</span>
                                    </span>
                                `).join('')}
                            </div>
                        ` : ''}
                    </div>
                `;
            });

            container.innerHTML = `
                <div class="tutorial-header">
                    <i class="bi bi-cast tutorial-header-icon"></i>
                    <h4 class="tutorial-title">Tour Guiado</h4>
                    <p class="tutorial-subtitle">Aprende a usar a plataforma em poucos passos</p>
                    <div class="tutorial-progress">
                        ${progressDots}
                    </div>
                </div>
                <div class="tutorial-content" id="tutorialContent">
                    ${stepsHtml}
                    <div class="tutorial-actions">
                        <button class="tutorial-btn tutorial-btn-secondary" onclick="window.tutorial.previous()">
                            <i class="bi bi-arrow-left"></i>
                            <span class="btn-text">Anterior</span>
                        </button>
                        <button class="tutorial-btn tutorial-btn-primary" onclick="window.tutorial.next()" id="tutorialNextBtn">
                            <span class="btn-text">Próximo</span>
                            <i class="bi bi-arrow-right"></i>
                        </button>
                        <span class="tutorial-skip" onclick="window.tutorial.hide()">
                            <i class="bi bi-x-lg"></i>
                            <span class="skip-text">Saltar</span>
                        </span>
                    </div>
                </div>
            `;

            document.body.appendChild(overlay);
            document.body.appendChild(container);

            // Mostrar com animação
            setTimeout(() => {
                overlay.style.display = 'block';
            }, 10);
        }

        showStep(index) {
            if (index < 0 || index >= this.steps.length) return;

            // Esconder todos os steps
            document.querySelectorAll('.tutorial-step').forEach(step => {
                step.classList.remove('active');
            });

            // Mostrar step atual
            const stepElement = document.getElementById(`step-${index}`);
            if (stepElement) {
                stepElement.classList.add('active');
            }

            // Atualizar dots
            document.querySelectorAll('.tutorial-progress-dot').forEach((dot, i) => {
                dot.classList.toggle('active', i === index);
            });

            // Atualizar botão próximo
            const nextBtn = document.getElementById('tutorialNextBtn');
            if (nextBtn) {
                if (index === this.steps.length - 1) {
                    nextBtn.innerHTML = '<i class="bi bi-check-circle"></i><span class="btn-text">Concluir</span>';
                } else {
                    nextBtn.innerHTML = '<span class="btn-text">Próximo</span><i class="bi bi-arrow-right"></i>';
                }
            }

            this.currentStep = index;
        }

        next() {
            if (this.currentStep < this.steps.length - 1) {
                this.showStep(this.currentStep + 1);
            } else {
                this.complete();
            }
        }

        previous() {
            if (this.currentStep > 0) {
                this.showStep(this.currentStep - 1);
            }
        }

        goToStep(index) {
            this.showStep(index);
        }

        complete() {
            localStorage.setItem('edsg_tutorial_completed', 'true');
            sessionStorage.removeItem('just_registered');

            // Mostrar mensagem de conclusão (opcional)
            if (typeof Swal !== 'undefined') {
                Swal.fire({
                    icon: 'success',
                    title: '🎉 Tutorial Concluído!',
                    text: 'Agora já estás pronto para explorar a EDSG!',
                    timer: 2000,
                    showConfirmButton: false,
                    position: 'center'
                });
            }

            this.hide();
        }

        hide() {
            const overlay = document.getElementById('tutorialOverlay');
            const container = document.getElementById('tutorialContainer');

            if (overlay) {
                overlay.style.display = 'none';
                setTimeout(() => overlay.remove(), 300);
            }
            if (container) {
                container.remove();
            }

            this.isVisible = false;
        }

        addHelpButton() {
            // Só adicionar se já viu o tutorial
            if (!this.hasSeenTutorial) return;

            // Verificar se já existe
            if (document.querySelector('.tutorial-help-btn')) return;

            const helpBtn = document.createElement('button');
            helpBtn.className = 'btn btn-primary tutorial-help-btn';
            helpBtn.innerHTML = '<i class="bi bi-question-circle"></i>';
            helpBtn.setAttribute('aria-label', 'Ajuda');
            helpBtn.title = 'Ver tutorial novamente';
            helpBtn.onclick = () => {
                localStorage.removeItem('edsg_tutorial_completed');
                this.hasSeenTutorial = false;
                this.show();
            };

            helpBtn.style.cssText = `
                position: fixed;
                bottom: 20px;
                right: 20px;
                width: 45px;
                height: 45px;
                border-radius: 50%;
                padding: 0;
                display: flex;
                align-items: center;
                justify-content: center;
                font-size: 1.5rem;
                box-shadow: 0 4px 12px rgba(102, 126, 234, 0.4);
                z-index: 999;
                cursor: pointer;
                transition: all 0.3s ease;
            `;

            document.body.appendChild(helpBtn);
        }
    }

    // Inicializar quando o DOM estiver pronto
    document.addEventListener('DOMContentLoaded', function () {
        console.log('📄 DOM carregado, a criar tutorial...');

        // Criar instância global
        window.tutorial = new TutorialManager();

        // Inicializar
        window.tutorial.init();
    });

})();